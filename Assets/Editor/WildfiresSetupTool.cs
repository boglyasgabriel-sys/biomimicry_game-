using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.IO;
using System.Linq;

/// <summary>
/// Outil éditeur : prépare le quiz Wildfires dans City_Summer (même modèle que flooding / traffic).
/// Menu : Biomimicry > Setup Wildfires (City_Summer)
/// Zone boisée = rectangle délimité par tree-type-D_32 (1), tree-type-D (17), tree-type-C_9 et tree-type-C_20.
///  - QuizBuildings/wildfires/Forest : tous les arbres de la zone (toujours visibles)
///  - QuizBuildings/wildfires/WildFires : le QuizTrigger "Wildfires" (déjà dans la scène, rangé ici)
///  - withWildfires (actif) : flammes + panache de fumée en lisière, arbres calcinés, braises au sol
///  - withoutWildfires (désactivé) : les arbres sains à la place des calcinés + 4 mâts de surveillance
///    surmontés d'un capteur en dôme ambré (récepteurs infrarouges des insectes pyrophiles)
///  - WildfiresReplacer sur QuizBuildings/wildfires, relié au QuizManager
/// Relançable sans risque.
/// </summary>
public static class WildfiresSetupTool
{
    const string ScenePath = "Assets/Scenes/City_Summer.unity";
    const string Folder = "Assets/materials/Wildfires";
    static readonly string[] Corners = { "tree-type-D_32 (1)", "tree-type-D (17)", "tree-type-C_9", "tree-type-C_20" };
    // Points de repère (le nom "tree-type-D (17)" existe plusieurs fois : on garde le plus proche de la zone)
    static readonly Vector2 ZoneHint = new Vector2(-48f, 149f);

    [MenuItem("Biomimicry/Setup Wildfires (City_Summer)")]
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
        if (EditorApplication.isPlaying) return "Wildfires setup : quitte le Play mode avant de lancer l'outil.";
        var scene = EditorSceneManager.GetActiveScene();
        GameObject quizBuildings = GameObject.Find("QuizBuildings");
        if (quizBuildings == null) return "Wildfires setup : QuizBuildings introuvable.";

        // --- Conteneurs ----------------------------------------------------------------
        Transform root = quizBuildings.transform.Find("wildfires");
        if (root == null)
        {
            GameObject w = new GameObject("wildfires");
            Undo.RegisterCreatedObjectUndo(w, "wildfires");
            w.transform.SetParent(quizBuildings.transform, false);
            root = w.transform;
        }
        Transform forest = root.Find("Forest");
        if (forest == null) { forest = new GameObject("Forest").transform; forest.SetParent(root, false); }

        // Remet dans Forest les arbres sains déplacés lors d'un lancement précédent
        Transform prevWithout = root.Find("withoutWildfires");
        if (prevWithout != null)
        {
            Transform prevHealthy = prevWithout.Find("HealthyTrees");
            if (prevHealthy != null)
                for (int i = prevHealthy.childCount - 1; i >= 0; i--) prevHealthy.GetChild(i).SetParent(forest, true);
            Object.DestroyImmediate(prevWithout.gameObject);
        }
        Transform prevWith = root.Find("withWildfires");
        if (prevWith != null) Object.DestroyImmediate(prevWith.gameObject);

        // --- Rectangle de la zone boisée --------------------------------------------------
        var all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude);
        var corners = new List<Vector3>();
        foreach (string n in Corners)
        {
            Transform best = all.Where(t => t.name == n)
                                .OrderBy(t => Vector2.Distance(new Vector2(t.position.x, t.position.z), ZoneHint))
                                .FirstOrDefault();
            if (best == null) return "Wildfires setup : arbre repère " + n + " introuvable.";
            corners.Add(best.position);
        }
        float minX = corners.Min(p => p.x) - 0.5f, maxX = corners.Max(p => p.x) + 0.5f;
        float minZ = corners.Min(p => p.z) - 0.5f, maxZ = corners.Max(p => p.z) + 0.5f;

        // Tous les arbres de la zone -> Forest
        int moved = 0;
        foreach (Transform t in all)
        {
            if (t == null || !t.name.StartsWith("tree-type")) continue;
            if (!PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject) && t.parent != null && t.parent.name.StartsWith("tree-type")) continue;
            Vector3 p = t.position;
            if (p.x < minX || p.x > maxX || p.z < minZ || p.z > maxZ) continue;
            if (t.IsChildOf(root)) continue;
            t.SetParent(forest, true);
            moved++;
        }
        var trees = new List<Transform>();
        foreach (Transform t in forest) trees.Add(t);
        if (trees.Count == 0) return "Wildfires setup : aucun arbre dans la zone.";

        // --- Lisière côté ville (le côté du rectangle le plus proche du centre de la ville) ----
        Vector3 cityCenter = Vector3.zero;
        int nb = 0;
        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
            if (r.bounds.size.y > 8f && r.bounds.size.x < 60f) { cityCenter += r.bounds.center; nb++; }
        cityCenter /= Mathf.Max(1, nb);
        Vector3 zc = new Vector3((minX + maxX) * 0.5f, 0f, (minZ + maxZ) * 0.5f);
        Vector3 toCity = cityCenter - zc;
        bool edgeIsZ = Mathf.Abs(toCity.z) / (maxZ - minZ) >= Mathf.Abs(toCity.x) / (maxX - minX);
        float edgeSign = edgeIsZ ? Mathf.Sign(toCity.z) : Mathf.Sign(toCity.x);
        // position sur la lisière : u = le long de la lisière (0..1), offset = distance vers la forêt (+) ou la ville (-)
        System.Func<float, float, Vector3> Edge = (u, offset) =>
        {
            if (edgeIsZ)
            {
                float z = edgeSign > 0 ? maxZ - offset : minZ + offset;
                return new Vector3(Mathf.Lerp(minX, maxX, u), 0f, z);
            }
            float x = edgeSign > 0 ? maxX - offset : minX + offset;
            return new Vector3(x, 0f, Mathf.Lerp(minZ, maxZ, u));
        };
        Vector3 intoForest = edgeIsZ ? new Vector3(0, 0, -edgeSign) : new Vector3(-edgeSign, 0, 0);
        float groundY = trees.Average(t => t.position.y);

        EnsureFolder(Folder);
        Material charred = CreateLit("Tree_Charred", new Color(0.08f, 0.07f, 0.06f), 0f, 0.05f);
        Material ember = CreateEmissive("Ember_Glow", new Color(1f, 0.32f, 0.05f), 3f);
        Material mast = CreateLit("Mast_Metal", new Color(0.78f, 0.80f, 0.82f), 0.7f, 0.5f);
        // ambre soutenu, émission modérée pour ne pas saturer en blanc
        Material dome = CreateEmissive("Sensor_AmberDome", new Color(1f, 0.42f, 0.02f), 0.9f);
        Material fireMat = CreateParticleMaterial("Fire_Particles", true);
        Material smokeMat = CreateParticleMaterial("Smoke_Particles", false);

        // --- withWildfires -----------------------------------------------------------------
        GameObject withW = Child("withWildfires", root);
        Vector3 fireCenter = Edge(0.5f, 5f);
        // foyer au milieu du groupe d'arbres le plus proche de la lisière
        Transform nearest = trees.OrderBy(t => Vector3.Distance(Flat(t.position), fireCenter)).First();
        fireCenter = new Vector3(nearest.position.x, groundY, nearest.position.z);

        // Les 5 arbres du foyer : version calcinée ici, version saine dans withoutWildfires
        var burnt = trees.OrderBy(t => Vector3.Distance(Flat(t.position), Flat(fireCenter))).Take(5).ToList();
        GameObject withoutW = Child("withoutWildfires", root);
        GameObject healthy = Child("HealthyTrees", withoutW.transform);
        GameObject burntGroup = Child("CharredTrees", withW.transform);
        var rng = new System.Random(3);
        foreach (Transform t in burnt)
        {
            GameObject copy = Object.Instantiate(t.gameObject, burntGroup.transform);
            copy.name = t.name + "_Charred";
            copy.transform.SetPositionAndRotation(t.position, t.rotation * Quaternion.Euler((float)rng.NextDouble() * 10f - 5f, 0f, (float)rng.NextDouble() * 10f - 5f));
            copy.transform.localScale = Vector3.Scale(t.lossyScale, new Vector3(0.85f, 0.9f, 0.85f));
            foreach (Renderer r in copy.GetComponentsInChildren<Renderer>())
                r.sharedMaterials = Enumerable.Repeat(charred, r.sharedMaterials.Length).ToArray();
            t.SetParent(healthy.transform, true); // l'arbre sain n'apparaît qu'après la bonne réponse
        }

        GameObject fire = Child("Fire", withW.transform);
        for (int i = 0; i < 4; i++)
        {
            float a = i * Mathf.PI * 0.5f + 0.4f;
            Vector3 p = fireCenter + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (i == 0 ? 0f : 2.6f) + Vector3.up * 0.3f;
            AddFlames(fire.transform, "Flames_" + i, p, fireMat, i == 0 ? 1.3f : 1f);
        }
        AddSmoke(fire.transform, fireCenter + Vector3.up * 4f, smokeMat);
        AddSparks(fire.transform, fireCenter + Vector3.up * 1f, fireMat);
        GameObject fireLight = new GameObject("FireLight", typeof(Light));
        fireLight.transform.SetParent(fire.transform, false);
        fireLight.transform.position = fireCenter + Vector3.up * 3f;
        Light fl = fireLight.GetComponent<Light>();
        fl.type = LightType.Point; fl.color = new Color(1f, 0.5f, 0.15f); fl.intensity = 10f; fl.range = 18f; fl.shadows = LightShadows.None;

        GameObject embers = Child("Embers", withW.transform);
        for (int i = 0; i < 18; i++)
        {
            float a = (float)rng.NextDouble() * Mathf.PI * 2f, d = 1f + (float)rng.NextDouble() * 6f;
            Vector3 p = fireCenter + new Vector3(Mathf.Cos(a) * d, 0.08f, Mathf.Sin(a) * d);
            float s = 0.25f + (float)rng.NextDouble() * 0.45f;
            Primitive(embers.transform, PrimitiveType.Sphere, "Ember", p, new Vector3(s * 1.4f, s * 0.35f, s), Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0), ember);
        }

        // --- withoutWildfires : mâts de surveillance en lisière --------------------------
        GameObject sensors = Child("FireSensors", withoutW.transform);
        for (int i = 0; i < 4; i++)
        {
            Vector3 b = Edge(0.12f + i * 0.25f, -2.5f); // juste devant la lisière, côté ville
            b.y = groundY;
            GameObject m = Child("SensorMast_" + i, sensors.transform);
            Primitive(m.transform, PrimitiveType.Cube, "Base", b + Vector3.up * 0.25f, new Vector3(1.2f, 0.5f, 1.2f), Quaternion.identity, mast);
            Primitive(m.transform, PrimitiveType.Cylinder, "Mast", b + Vector3.up * 4.5f, new Vector3(0.35f, 4f, 0.35f), Quaternion.identity, mast);
            Primitive(m.transform, PrimitiveType.Cube, "Arm", b + Vector3.up * 8.4f + intoForest * 0.6f, new Vector3(0.2f, 0.2f, 0.2f) + Abs(intoForest) * 1.2f, Quaternion.identity, mast);
            // capteur en dôme ambré incliné vers la forêt
            Quaternion look = Quaternion.LookRotation(intoForest + Vector3.down * 0.35f) * Quaternion.Euler(90f, 0f, 0f);
            Vector3 headPos = b + Vector3.up * 8.6f + intoForest * 1.2f;
            Primitive(m.transform, PrimitiveType.Cylinder, "SensorHead", headPos, new Vector3(0.9f, 0.18f, 0.9f), look, mast);
            Primitive(m.transform, PrimitiveType.Sphere, "AmberDome", headPos + look * Vector3.up * 0.2f, new Vector3(0.85f, 0.55f, 0.85f), look, dome);
            GameObject lgo = new GameObject("SensorGlow", typeof(Light));
            lgo.transform.SetParent(m.transform, false);
            lgo.transform.position = headPos + intoForest * 0.6f;
            Light l = lgo.GetComponent<Light>();
            l.type = LightType.Point; l.color = new Color(1f, 0.6f, 0.15f); l.intensity = 2.5f; l.range = 5f; l.shadows = LightShadows.None;
        }
        withoutW.SetActive(false);

        // --- QuizTrigger existant -> QuizBuildings/wildfires ------------------------------
        string trigInfo = "! QuizTrigger Wildfires introuvable";
        foreach (QuizTrigger qt in Object.FindObjectsByType<QuizTrigger>(FindObjectsInactive.Include))
        {
            if ((qt.customQuestionID ?? "").Trim() != "Wildfires" && qt.name.Trim() != "Wildfires") continue;
            qt.transform.SetParent(root, true);
            qt.customQuestionID = "Wildfires";
            // juste à côté du foyer, côté ville, et hors du panache de fumée
            qt.transform.position = new Vector3(fireCenter.x, groundY + 12f, fireCenter.z) - intoForest * 7f;
            EditorUtility.SetDirty(qt);
            trigInfo = "trigger " + qt.name + " @" + qt.transform.position;
            break;
        }

        // --- WildfiresReplacer + QuizManager ----------------------------------------------
        WildfiresReplacer replacer = root.GetComponent<WildfiresReplacer>();
        if (replacer == null) replacer = Undo.AddComponent<WildfiresReplacer>(root.gameObject);
        replacer.withWildfires = withW;
        replacer.withoutWildfires = withoutW;
        replacer.isReplaced = false;
        EditorUtility.SetDirty(replacer);

        QuizManager qm = Object.FindAnyObjectByType<QuizManager>(FindObjectsInactive.Include);
        if (qm != null) { qm.wildfiresReplacer = replacer; EditorUtility.SetDirty(qm); }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "Wildfires setup OK : zone x[" + minX.ToString("F0") + ";" + maxX.ToString("F0") + "] z[" + minZ.ToString("F0") + ";" + maxZ.ToString("F0") +
               "], " + trees.Count + " arbres (" + moved + " déplacés), foyer @" + fireCenter + ", lisière " + (edgeIsZ ? "Z" : "X") + (edgeSign > 0 ? "+" : "-") +
               ", " + trigInfo + (qm == null ? "\n  ! QuizManager introuvable" : "");
    }

    // --- Particules --------------------------------------------------------------------

    static ParticleSystem NewSystem(Transform parent, string name, Vector3 pos, Quaternion rot, Material mat)
    {
        GameObject fx = new GameObject(name);
        fx.transform.SetParent(parent, false);
        fx.transform.SetPositionAndRotation(pos, rot);
        ParticleSystem ps = fx.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystemRenderer r = fx.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return ps;
    }

    static void AddFlames(Transform parent, string name, Vector3 pos, Material mat, float scale)
    {
        ParticleSystem ps = NewSystem(parent, name, pos, Quaternion.Euler(-90f, 0f, 0f), mat);
        var main = ps.main;
        main.loop = true; main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.3f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2f * scale, 4f * scale);
        main.startSize = new ParticleSystem.MinMaxCurve(1.6f * scale, 3.2f * scale);
        main.startColor = new Color(1f, 0.6f, 0.15f, 1f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 150;
        var em = ps.emission; em.rateOverTime = 45f * scale;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 12f; sh.radius = 1.2f * scale;
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.9f, 0.4f), 0f), new GradientColorKey(new Color(1f, 0.45f, 0.08f), 0.4f), new GradientColorKey(new Color(0.8f, 0.1f, 0.03f), 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.6f, 0.6f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var size = ps.sizeOverLifetime; size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));
        ps.Play();
    }

    static void AddSmoke(Transform parent, Vector3 pos, Material mat)
    {
        ParticleSystem ps = NewSystem(parent, "SmokePlume", pos, Quaternion.Euler(-90f, 0f, 0f), mat);
        var main = ps.main;
        main.loop = true; main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 3.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(4f, 7f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.35f, 0.34f, 0.34f, 0.8f), new Color(0.55f, 0.54f, 0.53f, 0.7f));
        main.gravityModifier = -0.02f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 200;
        var em = ps.emission; em.rateOverTime = 14f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 18f; sh.radius = 2.5f;
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(new Color(0.3f, 0.29f, 0.29f), 0f), new GradientColorKey(new Color(0.6f, 0.6f, 0.6f), 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0.7f, 0.6f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var size = ps.sizeOverLifetime; size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2.2f));
        var noise = ps.noise; noise.enabled = true; noise.strength = 0.6f; noise.frequency = 0.2f;
        ps.Play();
    }

    static void AddSparks(Transform parent, Vector3 pos, Material mat)
    {
        ParticleSystem ps = NewSystem(parent, "Sparks", pos, Quaternion.Euler(-90f, 0f, 0f), mat);
        var main = ps.main;
        main.loop = true; main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 3f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.25f);
        main.startColor = new Color(1f, 0.7f, 0.25f, 1f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 120;
        var em = ps.emission; em.rateOverTime = 30f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 25f; sh.radius = 2.5f;
        var noise = ps.noise; noise.enabled = true; noise.strength = 1.2f; noise.frequency = 0.8f;
        ps.Play();
    }

    static Material CreateParticleMaterial(string name, bool additive)
    {
        string path = Folder + "/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            Material src = null;
            foreach (ParticleSystemRenderer r in Object.FindObjectsByType<ParticleSystemRenderer>(FindObjectsInactive.Include))
                if (r.sharedMaterial != null && r.sharedMaterial.shader.name.Contains("Particle") && !r.sharedMaterial.name.Contains("Fire") && !r.sharedMaterial.name.Contains("Smoke_Particles"))
                { src = r.sharedMaterial; break; }
            m = src != null ? new Material(src) : new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            AssetDatabase.CreateAsset(m, path);
        }
        if (m.HasProperty("_Blend")) m.SetFloat("_Blend", additive ? 2f : 0f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
        EditorUtility.SetDirty(m);
        return m;
    }

    // --- Utilitaires -----------------------------------------------------------------------

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

    static GameObject Child(string name, Transform parent)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = Vector3.zero;
        return go;
    }

    static void Primitive(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 size, Quaternion rot, Material mat)
    {
        GameObject s = GameObject.CreatePrimitive(type);
        s.name = name;
        Object.DestroyImmediate(s.GetComponent<Collider>());
        s.transform.SetParent(parent, true);
        s.transform.SetPositionAndRotation(pos, rot);
        s.transform.localScale = size;
        s.GetComponent<MeshRenderer>().sharedMaterial = mat;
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

    static Material CreateEmissive(string name, Color color, float intensity)
    {
        Material m = CreateLit(name, color, 0f, 0.6f);
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; // sinon URP retire _EMISSION à l'import
        m.SetColor("_EmissionColor", color * intensity);
        EditorUtility.SetDirty(m);
        return m;
    }

    static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
    }
}
