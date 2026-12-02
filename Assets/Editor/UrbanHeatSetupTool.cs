using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Outil éditeur : prépare la solution du quiz UrbanHeat dans City_Summer.
/// Menu : Biomimicry > Setup Urban Heat (City_Summer)
///  - prend les bâtiments rangés sous QuizBuildings/HotSuburbs (sinon ceux sous chaque fumée)
///  - crée les cheminées "termitière" sur leurs toits (parent TermiteChimneys, désactivé)
///  - crée des copies claires / terre crue de leurs matériaux de façade
///  - ajoute et remplit un UrbanHeatReplacer, puis le relie au QuizManager
/// Relançable sans risque : les anciens objets générés sont remplacés.
/// </summary>
public static class UrbanHeatSetupTool
{
    const string ScenePath = "Assets/Scenes/City_Summer.unity";
    const string MaterialFolder = "Assets/materials/UrbanHeat";
    static readonly Color Sand = new Color(0.97f, 0.92f, 0.80f);

    [MenuItem("Biomimicry/Setup Urban Heat (City_Summer)")]
    public static void Setup()
    {
        if (EditorSceneManager.GetActiveScene().path != ScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
        Debug.Log(Run());
    }

    /// <summary>Exécute la mise en place et renvoie un rapport texte.</summary>
    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        var scene = EditorSceneManager.GetActiveScene();

        if (EditorApplication.isPlaying) return "UrbanHeat setup : quitte le Play mode avant de lancer l'outil.";
        GameObject quizBuildings = GameObject.Find("QuizBuildings");
        Transform smokeT = quizBuildings != null ? FindDeep(quizBuildings.transform, "HotSuburbs") : null;
        if (smokeT == null) return "UrbanHeat setup : QuizBuildings/HotSuburbs introuvable.";
        GameObject smokeRoot = smokeT.gameObject;

        // --- 1. Bâtiments concernés -------------------------------------------------
        // Cas principal : les immeubles sont rangés directement sous HotSuburbs avec les fumées
        var buildingRoots = new List<GameObject>();
        foreach (Transform child in smokeT)
            if (child.GetComponent<ParticleSystem>() == null && child.GetComponentInChildren<MeshRenderer>(true) != null)
                buildingRoots.Add(child.gameObject);
        if (buildingRoots.Count > 0)
            log.AppendLine("  " + buildingRoots.Count + " bâtiment(s) trouvés sous HotSuburbs");
        else
            FindBuildingsUnderSmoke(smokeRoot, quizBuildings, buildingRoots, log);
        if (buildingRoots.Count == 0) return log.Insert(0, "UrbanHeat setup : aucun bâtiment trouvé.\n").ToString();

        var targetRenderers = buildingRoots.SelectMany(g => g.GetComponentsInChildren<MeshRenderer>(true)).Distinct().ToList();

        // --- 2. Matériaux -------------------------------------------------------------
        EnsureFolder(MaterialFolder);
        Material terracotta = CreateLitMaterial("Chimney_Terracotta", new Color(0.78f, 0.43f, 0.28f), 0f, 0.15f);
        Material stone      = CreateLitMaterial("Chimney_LightStone", new Color(0.88f, 0.85f, 0.78f), 0f, 0.1f);
        Material metal      = CreateLitMaterial("Chimney_VentMetal",  new Color(0.62f, 0.65f, 0.68f), 0.8f, 0.55f);

        // Seules les façades changent : les vitres gardent leur matériau
        var swaps = new List<UrbanHeatReplacer.MaterialSwap>();
        foreach (Material src in targetRenderers.SelectMany(r => r.sharedMaterials)
                     .Where(m => m != null && !m.name.ToLower().Contains("window")).Distinct())
        {
            swaps.Add(new UrbanHeatReplacer.MaterialSwap { original = src, cool = CreateCoolCopy(src) });
        }

        // --- 3. Cheminées termitière ---------------------------------------------------
        // Les cheminées vont à côté de HotSuburbs (ex: QuizBuildings/urbanHeat)
        Transform chimneyParent = smokeT.parent;
        Transform oldChimneys = FindDeep(quizBuildings.transform, "TermiteChimneys");
        if (oldChimneys != null) Object.DestroyImmediate(oldChimneys.gameObject);
        GameObject chimneys = new GameObject("TermiteChimneys");
        Undo.RegisterCreatedObjectUndo(chimneys, "Termite Chimneys");
        chimneys.transform.SetParent(chimneyParent, false);

        Material[] palette = { terracotta, stone, metal };
        int idx = 0;
        foreach (GameObject building in buildingRoots)
        {
            Bounds b = CombinedBounds(building);
            float foot = Mathf.Min(b.size.x, b.size.z);
            float radius = Mathf.Max(0.15f, foot * 0.07f);
            float baseH = Mathf.Max(0.6f, foot * 0.25f);
            Vector3 roof = new Vector3(b.center.x, b.max.y, b.center.z);

            GameObject group = new GameObject("Chimneys_" + building.name);
            group.transform.SetParent(chimneys.transform, false);
            group.transform.position = roof;

            // 3 conduits de hauteurs décalées, regroupés comme les cheminées d'une termitière
            Vector3[] offsets = { new Vector3(-0.18f, 0, -0.12f), new Vector3(0.15f, 0, -0.05f), new Vector3(0f, 0, 0.18f) };
            float[] heights = { 1.0f, 1.45f, 0.7f };
            for (int i = 0; i < 3; i++)
            {
                Material mat = palette[(idx + i) % palette.Length];
                float h = baseH * heights[i];
                Vector3 pos = roof + offsets[i] * foot;
                CreateCylinder("Duct_" + i, group.transform, pos + Vector3.up * (h * 0.5f), radius, h, mat);
                // petit chapeau de ventilation plus large
                CreateCylinder("Cap_" + i, group.transform, pos + Vector3.up * (h + radius * 0.25f), radius * 1.35f, radius * 0.5f, metal);
            }
            idx++;
        }
        chimneys.SetActive(false);

        // --- 4. UrbanHeatReplacer + lien avec le QuizManager ---------------------------
        UrbanHeatReplacer replacer = quizBuildings.GetComponent<UrbanHeatReplacer>();
        if (replacer == null) replacer = Undo.AddComponent<UrbanHeatReplacer>(quizBuildings);
        replacer.smokeRoot = smokeRoot;
        replacer.termiteChimneys = chimneys;
        replacer.targetBuildings = targetRenderers.Cast<Renderer>().ToList();
        replacer.materialSwaps = swaps;
        replacer.isApplied = false;
        EditorUtility.SetDirty(replacer);

        QuizManager qm = Object.FindAnyObjectByType<QuizManager>(FindObjectsInactive.Include);
        if (qm != null)
        {
            qm.urbanHeatReplacer = replacer;
            EditorUtility.SetDirty(qm);
        }
        else log.AppendLine("  ! QuizManager introuvable : assigne urbanHeatReplacer à la main.");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        log.Insert(0, "UrbanHeat setup OK : " + buildingRoots.Count + " bâtiment(s), " + targetRenderers.Count +
                      " renderer(s), " + swaps.Count + " matériau(x) clair(s).\n");
        return log.ToString();
    }

    // ---------------------------------------------------------------------------------

    // Repli : bâtiment dont l'emprise contient chaque fumée
    static void FindBuildingsUnderSmoke(GameObject smokeRoot, GameObject quizBuildings, List<GameObject> buildingRoots,
                                        System.Text.StringBuilder log)
    {
        MeshRenderer[] all = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude)
            .Where(r => !r.transform.IsChildOf(quizBuildings.transform)
                        && r.GetComponentInParent<QuizTrigger>() == null
                        && r.bounds.size.y > 4f && r.bounds.size.x < 60f && r.bounds.size.z < 60f)
            .ToArray();

        foreach (ParticleSystem ps in smokeRoot.GetComponentsInChildren<ParticleSystem>(true))
        {
            Vector3 p = ps.transform.position;
            MeshRenderer best = null;
            float bestDist = 12f;
            foreach (MeshRenderer r in all)
            {
                float d = Vector2.Distance(new Vector2(r.bounds.center.x, r.bounds.center.z), new Vector2(p.x, p.z));
                if (d < bestDist) { bestDist = d; best = r; }
            }
            if (best == null) { log.AppendLine("  ! aucun bâtiment près de " + ps.name + " @" + p); continue; }

            GameObject root = PrefabUtility.GetNearestPrefabInstanceRoot(best.gameObject);
            if (root == null || CombinedBounds(root).size.x > 60f || CombinedBounds(root).size.z > 60f) root = best.gameObject;
            if (!buildingRoots.Contains(root)) buildingRoots.Add(root);
            log.AppendLine("  fumée " + ps.name + " -> " + root.name);
        }
    }

    static Transform FindDeep(Transform root, string name)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        return null;
    }

    static Bounds CombinedBounds(GameObject go)
    {
        Renderer[] rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        Bounds b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        return b;
    }

    static void CreateCylinder(string name, Transform parent, Vector3 worldPos, float radius, float height, Material mat)
    {
        GameObject c = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        c.name = name;
        Object.DestroyImmediate(c.GetComponent<Collider>()); // ne doit pas bloquer les clics sur les quiz
        c.transform.SetParent(parent, true);
        c.transform.position = worldPos;
        c.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f); // cylindre Unity = 2 unités de haut
        c.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }

    static Material CreateLitMaterial(string name, Color color, float metallic, float smoothness)
    {
        string path = MaterialFolder + "/" + name + ".mat";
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

    /// <summary>
    /// Copie claire "terre crue" d'un matériau de façade : teinte sable, aspect mat (paroi poreuse)
    /// et léger auto-éclairage pour éclaircir la texture d'origine (albédo plus élevé).
    /// </summary>
    static Material CreateCoolCopy(Material src)
    {
        string safeName = string.Concat(src.name.Split(System.IO.Path.GetInvalidFileNameChars()));
        string path = MaterialFolder + "/" + safeName + "_TermiteCool.mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) AssetDatabase.DeleteAsset(path);

        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        Texture baseMap = src.HasProperty("_BaseMap") ? src.GetTexture("_BaseMap")
                        : src.HasProperty("_MainTex") ? src.GetTexture("_MainTex") : null;

        Material m = src.shader == lit ? new Material(src) : new Material(lit);
        m.name = safeName + "_TermiteCool";
        if (baseMap != null)
        {
            m.SetTexture("_BaseMap", baseMap);
            if (src.HasProperty("_BaseMap"))
            {
                m.SetTextureScale("_BaseMap", src.GetTextureScale("_BaseMap"));
                m.SetTextureOffset("_BaseMap", src.GetTextureOffset("_BaseMap"));
            }
        }
        m.SetColor("_BaseColor", Sand);
        m.SetFloat("_Smoothness", 0.05f);
        m.SetFloat("_Metallic", 0f);

        // Éclaircit la façade (une teinte multiplicative seule ne peut que l'assombrir)
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; // sinon URP retire _EMISSION à l'import
        if (baseMap != null) m.SetTexture("_EmissionMap", baseMap);
        m.SetColor("_EmissionColor", Sand * 0.3f);

        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string parent = System.IO.Path.GetDirectoryName(folder).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(folder));
    }
}
