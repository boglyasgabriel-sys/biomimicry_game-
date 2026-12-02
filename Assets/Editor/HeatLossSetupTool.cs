using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

/// <summary>
/// Outil éditeur : prépare le quiz HeatLoss dans City_Winter (même modèle que flooding / traffic).
/// Menu : Biomimicry > Setup Heat Loss (City_Winter)
///  - QuizzBat/heatLoss/HeatLoss : QuizTrigger (copie du trigger TrafficJams) près de cb-apartment-F_1
///  - QuizzBat/heatLoss/withHeatLoss (actif) : le bâtiment + chaleur orange qui s'échappe + givre bleu
///  - QuizzBat/heatLoss/withoutHeatLoss (désactivé) : copie du bâtiment avec habillage "ours polaire"
///    (panneaux anthracite + couche translucide blanc-bleuté) et fenêtres chaudes éclairées
///  - HeatLossReplacer sur QuizzBat/heatLoss, relié au QuizManager
/// Relançable sans risque.
/// </summary>
public static class HeatLossSetupTool
{
    const string ScenePath = "Assets/Scenes/City_Winter.unity";
    const string BuildingName = "cb-apartment-F_1";
    const string Folder = "Assets/materials/HeatLoss";

    [MenuItem("Biomimicry/Setup Heat Loss (City_Winter)")]
    public static void Setup()
    {
        if (EditorSceneManager.GetActiveScene().path != ScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
        Debug.Log(Run());
    }

    public static string Run()
    {
        if (EditorApplication.isPlaying) return "HeatLoss setup : quitte le Play mode avant de lancer l'outil.";
        var scene = EditorSceneManager.GetActiveScene();

        GameObject quizzBat = GameObject.Find("QuizzBat");
        if (quizzBat == null) return "HeatLoss setup : QuizzBat introuvable.";

        // --- Conteneurs -------------------------------------------------------------------
        Transform heatLossT = quizzBat.transform.Find("heatLoss");
        if (heatLossT == null)
        {
            GameObject hl = new GameObject("heatLoss");
            Undo.RegisterCreatedObjectUndo(hl, "heatLoss");
            hl.transform.SetParent(quizzBat.transform, false);
            heatLossT = hl.transform;
        }
        Transform oldWithout = heatLossT.Find("withoutHeatLoss");
        if (oldWithout != null) Object.DestroyImmediate(oldWithout.gameObject);

        // Le bâtiment d'origine (où qu'il soit : dans City ou déjà dans withHeatLoss)
        GameObject building = null;
        foreach (Transform tr in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            if (tr.name == BuildingName && tr.gameObject.scene == scene) { building = tr.gameObject; break; }
        if (building == null) return "HeatLoss setup : " + BuildingName + " introuvable.";

        Transform withT = heatLossT.Find("withHeatLoss");
        if (withT == null)
        {
            GameObject wc = new GameObject("withHeatLoss");
            Undo.RegisterCreatedObjectUndo(wc, "withHeatLoss");
            wc.transform.SetParent(heatLossT, false);
            withT = wc.transform;
        }
        withT.gameObject.SetActive(true);
        building.transform.SetParent(withT, true);
        // supprime les anciens effets générés (tout sauf le bâtiment)
        for (int i = withT.childCount - 1; i >= 0; i--)
            if (withT.GetChild(i).gameObject != building) Object.DestroyImmediate(withT.GetChild(i).gameObject);

        MeshRenderer buildingRenderer = building.GetComponent<MeshRenderer>();
        Bounds b = buildingRenderer.bounds;

        EnsureFolder(Folder);
        Material heatMat = CreateHeatParticleMaterial();
        Material ice = CreateLit("Frost_Ice", new Color(0.72f, 0.88f, 1f), 0f, 0.85f);
        Material dark = CreateLit("PolarBear_DarkSkin", new Color(0.10f, 0.10f, 0.12f), 0.1f, 0.35f);
        Material fur = CreateTransparentLit("PolarBear_TranslucentFur", new Color(0.88f, 0.95f, 1f, 0.32f), 0.9f);
        Material warmWindows = CreateWarmWindows(buildingRenderer.sharedMaterials);

        // --- withHeatLoss : chaleur qui s'échappe + givre ---------------------------------
        GameObject heat = Child("HeatEscaping", withT);
        // une émission par façade (vers l'extérieur) + une au-dessus du toit
        Vector3 c = b.center, e = b.extents;
        AddHeatEmitter(heat.transform, "Heat_North", new Vector3(c.x, c.y, b.max.z + 0.3f), Quaternion.Euler(0, 0, 0), new Vector3(e.x * 2f, e.y * 1.8f, 0.2f), heatMat);
        AddHeatEmitter(heat.transform, "Heat_South", new Vector3(c.x, c.y, b.min.z - 0.3f), Quaternion.Euler(0, 180, 0), new Vector3(e.x * 2f, e.y * 1.8f, 0.2f), heatMat);
        AddHeatEmitter(heat.transform, "Heat_East",  new Vector3(b.max.x + 0.3f, c.y, c.z), Quaternion.Euler(0, 90, 0), new Vector3(e.z * 2f, e.y * 1.8f, 0.2f), heatMat);
        AddHeatEmitter(heat.transform, "Heat_West",  new Vector3(b.min.x - 0.3f, c.y, c.z), Quaternion.Euler(0, 270, 0), new Vector3(e.z * 2f, e.y * 1.8f, 0.2f), heatMat);
        AddHeatEmitter(heat.transform, "Heat_Roof",  new Vector3(c.x, b.max.y + 0.3f, c.z), Quaternion.Euler(-90, 0, 0), new Vector3(e.x * 1.8f, e.z * 1.8f, 0.2f), heatMat);

        GameObject frost = Child("Frost", withT);
        float t = 0.45f; // épaisseur des plaques
        // rebords du toit
        Slab(frost.transform, "RoofEdge_N", new Vector3(c.x, b.max.y - 0.1f, b.max.z), new Vector3(e.x * 2f + 0.4f, t, 0.9f), ice);
        Slab(frost.transform, "RoofEdge_S", new Vector3(c.x, b.max.y - 0.1f, b.min.z), new Vector3(e.x * 2f + 0.4f, t, 0.9f), ice);
        Slab(frost.transform, "RoofEdge_E", new Vector3(b.max.x, b.max.y - 0.1f, c.z), new Vector3(0.9f, t, e.z * 2f + 0.4f), ice);
        Slab(frost.transform, "RoofEdge_W", new Vector3(b.min.x, b.max.y - 0.1f, c.z), new Vector3(0.9f, t, e.z * 2f + 0.4f), ice);
        // congères au pied des murs
        float g = b.min.y + 0.35f;
        Slab(frost.transform, "WallBase_N", new Vector3(c.x, g, b.max.z + 0.5f), new Vector3(e.x * 2f + 1.2f, 0.7f, 1.0f), ice);
        Slab(frost.transform, "WallBase_S", new Vector3(c.x, g, b.min.z - 0.5f), new Vector3(e.x * 2f + 1.2f, 0.7f, 1.0f), ice);
        Slab(frost.transform, "WallBase_E", new Vector3(b.max.x + 0.5f, g, c.z), new Vector3(1.0f, 0.7f, e.z * 2f), ice);
        Slab(frost.transform, "WallBase_W", new Vector3(b.min.x - 0.5f, g, c.z), new Vector3(1.0f, 0.7f, e.z * 2f), ice);

        // --- withoutHeatLoss : habillage ours polaire + fenêtres chaudes ---------------------
        GameObject without = Child("withoutHeatLoss", heatLossT);
        // copie exacte du bâtiment de la scène (garde ses matériaux et son échelle)
        GameObject insulated = Object.Instantiate(building, without.transform);
        insulated.name = BuildingName + "_Insulated";
        insulated.transform.SetPositionAndRotation(building.transform.position, building.transform.rotation);
        insulated.transform.localScale = building.transform.localScale;
        MeshRenderer insR = insulated.GetComponent<MeshRenderer>();
        Material[] mats = insR.sharedMaterials;
        for (int i = 0; i < mats.Length; i++)
            if (mats[i] != null && mats[i].name.ToLower().Contains("window")) mats[i] = warmWindows;
        insR.sharedMaterials = mats;

        GameObject cladding = Child("PolarBearCladding", without.transform);
        // "peau noire" : panneaux anthracite en bandeaux (socle, corniche) et en pilastres d'angle
        float o = 0.12f, pw = 1.4f, ph = 1.6f;
        float x0 = b.min.x - o, x1 = b.max.x + o, z0 = b.min.z - o, z1 = b.max.z + o;
        float w = x1 - x0, d = z1 - z0, h = b.size.y;
        foreach (float y in new[] { b.min.y + ph * 0.5f + 0.3f, b.max.y - ph * 0.5f })
        {
            Slab(cladding.transform, "Band_N", new Vector3(c.x, y, z1), new Vector3(w, ph, 0.25f), dark);
            Slab(cladding.transform, "Band_S", new Vector3(c.x, y, z0), new Vector3(w, ph, 0.25f), dark);
            Slab(cladding.transform, "Band_E", new Vector3(x1, y, c.z), new Vector3(0.25f, ph, d), dark);
            Slab(cladding.transform, "Band_W", new Vector3(x0, y, c.z), new Vector3(0.25f, ph, d), dark);
        }
        foreach (var corner in new[] { new Vector2(x0, z0), new Vector2(x0, z1), new Vector2(x1, z0), new Vector2(x1, z1) })
            Slab(cladding.transform, "Corner", new Vector3(corner.x, c.y, corner.y), new Vector3(pw, h, pw), dark);

        // "poils creux translucides" : fine couche blanc-bleuté sur toute la façade
        float fo = 0.55f;
        Slab(cladding.transform, "Fur_N", new Vector3(c.x, c.y, b.max.z + fo), new Vector3(w + 2f * fo, h, 0.06f), fur);
        Slab(cladding.transform, "Fur_S", new Vector3(c.x, c.y, b.min.z - fo), new Vector3(w + 2f * fo, h, 0.06f), fur);
        Slab(cladding.transform, "Fur_E", new Vector3(b.max.x + fo, c.y, c.z), new Vector3(0.06f, h, d + 2f * fo), fur);
        Slab(cladding.transform, "Fur_W", new Vector3(b.min.x - fo, c.y, c.z), new Vector3(0.06f, h, d + 2f * fo), fur);
        Slab(cladding.transform, "Fur_Roof", new Vector3(c.x, b.max.y + 0.1f, c.z), new Vector3(w + 2f * fo, 0.06f, d + 2f * fo), fur);

        // Lumière chaude douce (la chaleur reste à l'intérieur)
        GameObject lights = Child("WarmLights", without.transform);
        for (int i = 0; i < 2; i++)
        {
            GameObject lgo = new GameObject("WarmLight_" + i, typeof(Light));
            lgo.transform.SetParent(lights.transform, false);
            lgo.transform.position = new Vector3(c.x, b.min.y + h * (i == 0 ? 0.3f : 0.7f), c.z);
            Light l = lgo.GetComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.68f, 0.3f);
            l.intensity = 6f;
            l.range = Mathf.Max(w, d) * 1.6f;
            l.shadows = LightShadows.None;
        }
        without.SetActive(false);

        // --- QuizTrigger "HeatLoss" (copie du trigger TrafficJams) -----------------------
        Transform oldTrig = heatLossT.Find("HeatLoss");
        if (oldTrig != null) Object.DestroyImmediate(oldTrig.gameObject);
        Transform template = FindDeep(quizzBat.transform, "TrafficJams");
        string trigInfo;
        if (template != null)
        {
            GameObject trig = Object.Instantiate(template.gameObject, heatLossT);
            trig.name = "HeatLoss";
            trig.SetActive(true);
            trig.transform.position = new Vector3(b.center.x, b.max.y + 4f, b.center.z) + Vector3.left * 0.5f;
            trig.transform.rotation = template.rotation;
            QuizTrigger qt = trig.GetComponent<QuizTrigger>();
            qt.customQuestionID = "HeatLoss";
            EditorUtility.SetDirty(qt);
            trigInfo = "trigger HeatLoss @" + trig.transform.position;
        }
        else trigInfo = "! trigger TrafficJams introuvable : crée le trigger HeatLoss à la main";

        // --- HeatLossReplacer + QuizManager -------------------------------------------------
        HeatLossReplacer replacer = heatLossT.GetComponent<HeatLossReplacer>();
        if (replacer == null) replacer = Undo.AddComponent<HeatLossReplacer>(heatLossT.gameObject);
        replacer.withHeatLoss = withT.gameObject;
        replacer.withoutHeatLoss = without;
        replacer.isReplaced = false;
        EditorUtility.SetDirty(replacer);

        QuizManager qm = Object.FindAnyObjectByType<QuizManager>(FindObjectsInactive.Include);
        if (qm != null) { qm.heatLossReplacer = replacer; EditorUtility.SetDirty(qm); }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "HeatLoss setup OK : " + trigInfo + (qm == null ? "\n  ! QuizManager introuvable" : "");
    }

    // ---------------------------------------------------------------------------------

    static GameObject Child(string name, Transform parent)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = Vector3.zero;
        return go;
    }

    static void Slab(Transform parent, string name, Vector3 center, Vector3 size, Material mat)
    {
        GameObject s = GameObject.CreatePrimitive(PrimitiveType.Cube);
        s.name = name;
        Object.DestroyImmediate(s.GetComponent<Collider>());
        s.transform.SetParent(parent, true);
        s.transform.position = center;
        s.transform.localScale = size;
        MeshRenderer r = s.GetComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        if (mat.renderQueue >= 3000) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    /// <summary>Émetteur rectangulaire : nappes orange/rouge semi-transparentes qui s'éloignent du mur et montent.</summary>
    static void AddHeatEmitter(Transform parent, string name, Vector3 pos, Quaternion rot, Vector3 area, Material mat)
    {
        GameObject fx = new GameObject(name);
        fx.transform.SetParent(parent, false);
        fx.transform.SetPositionAndRotation(pos, rot);

        ParticleSystem ps = fx.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 2.6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
        main.startSize = new ParticleSystem.MinMaxCurve(2.5f, 4.5f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.55f, 0.1f, 0.55f), new Color(1f, 0.25f, 0.05f, 0.45f));
        main.gravityModifier = -0.06f; // l'air chaud monte
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 200;

        var emission = ps.emission;
        emission.rateOverTime = Mathf.Clamp(area.x * area.y * 0.18f, 8f, 45f);

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = area;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.6f, 0.15f), 0f), new GradientColorKey(new Color(0.9f, 0.15f, 0.05f), 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.7f, 1f, 1.6f));

        ParticleSystemRenderer r = fx.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ps.Play();
    }

    static Material CreateHeatParticleMaterial()
    {
        string path = Folder + "/HeatEscape_Particles.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            Material src = null;
            foreach (ParticleSystemRenderer r in Object.FindObjectsByType<ParticleSystemRenderer>(FindObjectsInactive.Include))
                if (r.sharedMaterial != null && r.sharedMaterial.shader.name.Contains("Particle")) { src = r.sharedMaterial; break; }
            m = src != null ? new Material(src) : new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            AssetDatabase.CreateAsset(m, path);
        }
        // Transparence classique (l'additif disparaît sur la neige très claire)
        if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material CreateLit(string name, Color color, float metallic, float smoothness)
    {
        string path = Folder + "/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Metallic", metallic);
        m.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material CreateTransparentLit(string name, Color color, float smoothness)
    {
        Material m = CreateLit(name, color, 0f, smoothness);
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
        m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.SetFloat("_Cull", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Fenêtres éclairées d'une lumière chaude (jaune orangé).</summary>
    static Material CreateWarmWindows(Material[] source)
    {
        Material src = null;
        foreach (Material mm in source) if (mm != null && mm.name.ToLower().Contains("window")) { src = mm; break; }
        string path = Folder + "/Windows_WarmGlow.mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) AssetDatabase.DeleteAsset(path);
        Material m = src != null ? new Material(src) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.name = "Windows_WarmGlow";
        m.SetColor("_BaseColor", new Color(1f, 0.86f, 0.55f));
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; // sinon URP retire _EMISSION à l'import
        m.SetColor("_EmissionColor", new Color(1f, 0.6f, 0.2f) * 1.6f);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static Transform FindDeep(Transform root, string name)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        return null;
    }

    static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
    }
}
