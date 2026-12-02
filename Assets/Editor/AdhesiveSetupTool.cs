using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.IO;

/// <summary>
/// Outil éditeur : prépare le quiz Adhesive dans City_Winter (même modèle que flooding / traffic).
/// Menu : Biomimicry > Setup Adhesive (City_Winter)
///  - QuizzBat/adhesive/Adhesive : QuizTrigger (copie du trigger TrafficJams) à côté du bâtiment en chantier
///  - QuizzBat/adhesive/withAdhesive (actif) : bâtiment + gravats, bidons, panneaux cassés, fumée toxique jaune-vert
///  - QuizzBat/adhesive/withoutAdhesive (désactivé) : copie du bâtiment habillée d'une grille de panneaux
///    et vitrages alignés reliés par des joints cyan (fixations sèches gecko) + zone propre avec pile de panneaux
///  - AdhesiveReplacer sur QuizzBat/adhesive, relié au QuizManager
/// Relançable sans risque.
/// </summary>
public static class AdhesiveSetupTool
{
    const string ScenePath = "Assets/Scenes/City_Winter.unity";
    const string BuildingName = "industrial-buildings-inconstruction-building";
    const string Folder = "Assets/materials/Adhesive";
    const string PropsFolder = "Assets/Loading Games/Toon City Pack/Prefabs/";

    [MenuItem("Biomimicry/Setup Adhesive (City_Winter)")]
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
        if (EditorApplication.isPlaying) return "Adhesive setup : quitte le Play mode avant de lancer l'outil.";
        var scene = EditorSceneManager.GetActiveScene();

        GameObject quizzBat = GameObject.Find("QuizzBat");
        if (quizzBat == null) return "Adhesive setup : QuizzBat introuvable.";

        // --- Conteneurs ----------------------------------------------------------------
        Transform root = quizzBat.transform.Find("adhesive");
        if (root == null)
        {
            GameObject a = new GameObject("adhesive");
            Undo.RegisterCreatedObjectUndo(a, "adhesive");
            a.transform.SetParent(quizzBat.transform, false);
            root = a.transform;
        }
        Transform oldWithout = root.Find("withoutAdhesive");
        if (oldWithout != null) Object.DestroyImmediate(oldWithout.gameObject);

        Transform withT = root.Find("withAdhesive");
        if (withT == null)
        {
            GameObject wc = new GameObject("withAdhesive");
            Undo.RegisterCreatedObjectUndo(wc, "withAdhesive");
            wc.transform.SetParent(root, false);
            withT = wc.transform;
        }
        withT.gameObject.SetActive(true);

        // Bâtiment : celui posé à la racine de la scène (ou déjà rangé dans withAdhesive)
        GameObject building = null;
        Transform existing = withT.Find(BuildingName);
        if (existing != null) building = existing.gameObject;
        else
            foreach (GameObject go in scene.GetRootGameObjects())
                if (go.name == BuildingName) { building = go; break; }
        if (building == null) return "Adhesive setup : " + BuildingName + " introuvable à la racine de la scène.";
        building.transform.SetParent(withT, true);
        for (int i = withT.childCount - 1; i >= 0; i--)
            if (withT.GetChild(i).gameObject != building) Object.DestroyImmediate(withT.GetChild(i).gameObject);

        // Le mesh inclut la grue et la dalle du chantier : on ne garde que la tour
        float groundY;
        Bounds b = FindTowerBounds(building, out groundY);
        Vector3 c = b.center;

        EnsureFolder(Folder);
        Material rubble   = CreateLit("Rubble_Concrete", new Color(0.55f, 0.53f, 0.50f), 0f, 0.1f);
        Material rubble2  = CreateLit("Rubble_Brick",    new Color(0.52f, 0.36f, 0.28f), 0f, 0.1f);
        Material barrel   = CreateLit("Barrel_Dark",     new Color(0.16f, 0.17f, 0.15f), 0.6f, 0.45f);
        Material barrelB  = CreateLit("Barrel_ToxicLid", new Color(0.55f, 0.62f, 0.15f), 0.3f, 0.4f);
        Material broken   = CreateLit("Panel_Broken",    new Color(0.70f, 0.68f, 0.62f), 0f, 0.2f);
        Material panel    = CreateLit("Panel_Modular",   new Color(0.90f, 0.91f, 0.93f), 0.1f, 0.4f);
        Material glass    = CreateLit("Panel_Glass",     new Color(0.25f, 0.42f, 0.60f), 0.2f, 0.92f);
        Material joint    = CreateEmissive("Joint_GeckoCyan", new Color(0.1f, 0.85f, 1f), 1.6f);
        Material clean    = CreateLit("Ground_Clean",    new Color(0.80f, 0.82f, 0.84f), 0f, 0.2f);
        Material fumesMat = CreateFumesMaterial();

        var rng = new System.Random(7);

        // --- withAdhesive : déchets au pied du bâtiment ----------------------------------
        GameObject debris = Child("Debris", withT);
        // zones de dépôt sur la dalle du chantier : face sud et face ouest (la grue est à l'est)
        var spots = new List<Vector3>();
        for (int i = 0; i < 4; i++) spots.Add(new Vector3(Mathf.Lerp(b.min.x + 1.5f, b.max.x - 1.5f, i / 3f), groundY, b.min.z - 2.8f));
        for (int i = 0; i < 4; i++) spots.Add(new Vector3(b.min.x - 3f, groundY, Mathf.Lerp(b.min.z + 1f, b.max.z - 1f, i / 3f)));

        for (int s = 0; s < spots.Count; s++)
        {
            Vector3 p = spots[s];
            switch (s % 4)
            {
                case 0: // tas de gravats
                    for (int k = 0; k < 9; k++)
                    {
                        Vector3 sz = new Vector3(R(rng, 0.4f, 1.2f), R(rng, 0.3f, 0.8f), R(rng, 0.4f, 1.1f));
                        Vector3 off = new Vector3(R(rng, -1.4f, 1.4f), sz.y * 0.4f + (k > 5 ? 0.5f : 0f), R(rng, -1.2f, 1.2f));
                        Block(debris.transform, "Rubble", p + off, sz, Quaternion.Euler(R(rng, -25, 25), R(rng, 0, 360), R(rng, -25, 25)), k % 3 == 0 ? rubble2 : rubble);
                    }
                    break;
                case 1: // bidons industriels sombres (un renversé)
                    for (int k = 0; k < 4; k++)
                    {
                        bool fallen = k == 3;
                        Vector3 off = new Vector3((k % 2) * 1.0f - 0.5f, fallen ? 0.4f : 0.6f, (k / 2) * 1.0f - 0.5f);
                        if (fallen) off = new Vector3(1.4f, 0.4f, 0.3f);
                        Quaternion rot = fallen ? Quaternion.Euler(90f, R(rng, 0, 360), 0f) : Quaternion.Euler(0f, R(rng, 0, 360), 0f);
                        Barrel(debris.transform, p + off, rot, barrel, barrelB);
                    }
                    break;
                case 2: // panneaux de façade cassés posés de travers
                    for (int k = 0; k < 3; k++)
                    {
                        Vector3 off = new Vector3(k * 1.1f - 1.1f, 1.1f, R(rng, -0.4f, 0.4f));
                        Block(debris.transform, "BrokenPanel", p + off, new Vector3(R(rng, 1.6f, 2.4f), R(rng, 1.8f, 2.6f), 0.15f),
                              Quaternion.Euler(R(rng, -35, -15), R(rng, -30, 30), R(rng, -20, 20)), broken);
                    }
                    Block(debris.transform, "BrokenPanel_Flat", p + new Vector3(0.5f, 0.12f, 1.5f), new Vector3(2.2f, 0.12f, 1.4f),
                          Quaternion.Euler(R(rng, -6, 6), R(rng, 0, 360), R(rng, -6, 6)), broken);
                    break;
                case 3: // props du pack : benne, sacs, cônes
                    Prop(debris.transform, "Urban Props/dumpster", p, R(rng, 0, 360));
                    Prop(debris.transform, "Urban Props/trash-bags", p + new Vector3(1.8f, 0, 1.0f), R(rng, 0, 360));
                    Prop(debris.transform, "Infrastructure/Props/traffic-cone", p + new Vector3(-1.8f, 0, 0.8f), R(rng, 0, 360), 25f);
                    break;
            }
        }
        Prop(debris.transform, "Infrastructure/Props/road-block-type-A", new Vector3(c.x, groundY, b.min.z - 4.5f), 0f);

        // Émanations toxiques jaune-vert depuis les joints de la façade
        GameObject fumes = Child("ToxicFumes", withT);
        for (int i = 0; i < 6; i++)
        {
            bool south = i % 2 == 0;
            float h = Mathf.Lerp(b.min.y + b.size.y * 0.2f, b.max.y - 1f, (i / 2) / 2f);
            Vector3 pos = south
                ? new Vector3(Mathf.Lerp(b.min.x + 3f, b.max.x - 3f, R(rng, 0.1f, 0.9f)), h, b.min.z - 0.3f)
                : new Vector3(b.min.x - 0.3f, h, Mathf.Lerp(b.min.z + 1f, b.max.z - 1f, R(rng, 0.1f, 0.9f)));
            AddFumes(fumes.transform, "Fumes_" + i, pos, fumesMat);
        }

        // --- withoutAdhesive : façade modulaire à joints gecko -----------------------------
        GameObject without = Child("withoutAdhesive", root);
        GameObject copy = Object.Instantiate(building, without.transform);
        copy.name = BuildingName + "_Modular";
        copy.transform.SetPositionAndRotation(building.transform.position, building.transform.rotation);
        copy.transform.localScale = building.transform.lossyScale;

        GameObject facade = Child("ModularFacade", without.transform);
        const float cell = 3.0f, gap = 0.12f, o = 0.2f;
        int rows = Mathf.Max(1, Mathf.FloorToInt((b.size.y - 0.5f) / 3.3f));
        float rowH = (b.size.y - 0.5f) / rows;
        // (coin de départ, direction, longueur, normale)
        var faces = new[]
        {
            (new Vector3(b.min.x, 0, b.min.z - o), Vector3.right,   b.size.x, Vector3.back),
            (new Vector3(b.max.x, 0, b.max.z + o), Vector3.left,    b.size.x, Vector3.forward),
            (new Vector3(b.max.x + o, 0, b.min.z), Vector3.forward, b.size.z, Vector3.right),
            (new Vector3(b.min.x - o, 0, b.max.z), Vector3.back,    b.size.z, Vector3.left),
        };
        int panels = 0;
        foreach (var f in faces)
        {
            int cols = Mathf.Max(1, Mathf.RoundToInt(f.Item3 / cell));
            float colW = f.Item3 / cols;
            Quaternion rot = Quaternion.LookRotation(f.Item4);
            for (int col = 0; col < cols; col++)
                for (int row = 0; row < rows; row++)
                {
                    Vector3 pos = f.Item1 + f.Item2 * (colW * (col + 0.5f));
                    pos.y = b.min.y + 0.3f + rowH * (row + 0.5f);
                    bool isGlass = (row > 0) && ((col + row) % 2 == 1);
                    Block(facade.transform, isGlass ? "Glazing" : "Panel", pos, new Vector3(colW - gap, rowH - gap, 0.2f), rot, isGlass ? glass : panel);
                    panels++;
                }
            // joints cyan : verticaux entre colonnes, horizontaux entre rangées
            for (int col = 0; col <= cols; col++)
            {
                Vector3 pos = f.Item1 + f.Item2 * (colW * col) + f.Item4 * 0.12f;
                pos.y = b.min.y + 0.3f + rowH * rows * 0.5f;
                Block(facade.transform, "Joint_V", pos, new Vector3(0.12f, rowH * rows, 0.08f), rot, joint);
            }
            for (int row = 0; row <= rows; row++)
            {
                Vector3 pos = f.Item1 + f.Item2 * (f.Item3 * 0.5f) + f.Item4 * 0.12f;
                pos.y = b.min.y + 0.3f + rowH * row;
                Block(facade.transform, "Joint_H", pos, new Vector3(f.Item3, 0.12f, 0.08f), rot, joint);
            }
        }

        // Zone propre au sol + pile de panneaux réutilisables intacts, bien rangée
        GameObject yard = Child("CleanYard", without.transform);
        Vector3 yardC = new Vector3(c.x, groundY, b.min.z - 2.6f);
        Block(yard.transform, "CleanGround", yardC + Vector3.up * 0.02f, new Vector3(b.size.x + 4f, 0.05f, 3.6f), Quaternion.identity, clean);
        for (int st = 0; st < 2; st++)
        {
            Vector3 sc = yardC + new Vector3(st == 0 ? -b.size.x * 0.3f : b.size.x * 0.3f, 0f, 0f);
            Block(yard.transform, "Pallet", sc + Vector3.up * 0.12f, new Vector3(3.2f, 0.24f, 2.2f), Quaternion.identity, rubble2);
            for (int k = 0; k < 6; k++)
            {
                Vector3 pp = sc + Vector3.up * (0.3f + k * 0.2f);
                Block(yard.transform, "StackedPanel", pp, new Vector3(3.0f, 0.16f, 2.0f), Quaternion.identity, k % 3 == 2 ? glass : panel);
                Block(yard.transform, "StackJoint", pp + Vector3.up * 0.09f, new Vector3(3.0f, 0.03f, 0.1f), Quaternion.identity, joint);
            }
        }
        without.SetActive(false);

        // --- QuizTrigger "Adhesive" (copie du trigger TrafficJams) ------------------------
        Transform oldTrig = root.Find("Adhesive");
        if (oldTrig != null) Object.DestroyImmediate(oldTrig.gameObject);
        Transform template = FindDeep(quizzBat.transform, "TrafficJams");
        string trigInfo = "! trigger TrafficJams introuvable : crée le trigger Adhesive à la main";
        if (template != null)
        {
            GameObject trig = Object.Instantiate(template.gameObject, root);
            trig.name = "Adhesive";
            trig.SetActive(true);
            trig.transform.position = new Vector3(b.min.x - 3f, b.max.y + 2f, c.z);
            trig.transform.rotation = template.rotation;
            QuizTrigger qt = trig.GetComponent<QuizTrigger>();
            qt.customQuestionID = "Adhesive";
            EditorUtility.SetDirty(qt);
            trigInfo = "trigger Adhesive @" + trig.transform.position;
        }

        // --- AdhesiveReplacer + QuizManager --------------------------------------------------
        AdhesiveReplacer replacer = root.GetComponent<AdhesiveReplacer>();
        if (replacer == null) replacer = Undo.AddComponent<AdhesiveReplacer>(root.gameObject);
        replacer.withAdhesive = withT.gameObject;
        replacer.withoutAdhesive = without;
        replacer.isReplaced = false;
        EditorUtility.SetDirty(replacer);

        QuizManager qm = Object.FindAnyObjectByType<QuizManager>(FindObjectsInactive.Include);
        if (qm != null) { qm.adhesiveReplacer = replacer; EditorUtility.SetDirty(qm); }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "Adhesive setup OK : " + panels + " panneaux de façade, " + trigInfo + (qm == null ? "\n  ! QuizManager introuvable" : "");
    }

    // ---------------------------------------------------------------------------------

    static float R(System.Random rng, float min, float max) => (float)(min + rng.NextDouble() * (max - min));

    static GameObject Child(string name, Transform parent)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = Vector3.zero;
        return go;
    }

    static void Block(Transform parent, string name, Vector3 pos, Vector3 size, Quaternion rot, Material mat)
    {
        GameObject s = GameObject.CreatePrimitive(PrimitiveType.Cube);
        s.name = name;
        Object.DestroyImmediate(s.GetComponent<Collider>());
        s.transform.SetParent(parent, true);
        s.transform.SetPositionAndRotation(pos, rot);
        s.transform.localScale = size;
        s.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }

    static void Barrel(Transform parent, Vector3 pos, Quaternion rot, Material body, Material lid)
    {
        GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        bar.name = "Barrel";
        Object.DestroyImmediate(bar.GetComponent<Collider>());
        bar.transform.SetParent(parent, true);
        bar.transform.SetPositionAndRotation(pos, rot);
        bar.transform.localScale = new Vector3(0.8f, 0.6f, 0.8f); // ~1,2 m de haut
        bar.GetComponent<MeshRenderer>().sharedMaterial = body;

        GameObject band = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        band.name = "Band";
        Object.DestroyImmediate(band.GetComponent<Collider>());
        band.transform.SetParent(bar.transform, false);
        band.transform.localPosition = new Vector3(0, 0.55f, 0);
        band.transform.localScale = new Vector3(1.02f, 0.12f, 1.02f);
        band.GetComponent<MeshRenderer>().sharedMaterial = lid;
    }

    static void Prop(Transform parent, string relPath, Vector3 pos, float yaw, float tilt = 0f)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PropsFolder + relPath + ".prefab");
        if (prefab == null) return;
        GameObject p = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        p.transform.SetPositionAndRotation(pos, Quaternion.Euler(tilt, yaw, 0f));
    }

    /// <summary>Panache de vapeur jaune-vert pâle (COV des colles) qui s'élève le long de la façade.</summary>
    static void AddFumes(Transform parent, string name, Vector3 pos, Material mat)
    {
        GameObject fx = new GameObject(name);
        fx.transform.SetParent(parent, false);
        fx.transform.SetPositionAndRotation(pos, Quaternion.Euler(-90f, 0f, 0f));

        ParticleSystem ps = fx.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
        main.startSize = new ParticleSystem.MinMaxCurve(2f, 3.8f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.85f, 0.95f, 0.35f, 0.6f), new Color(0.65f, 0.85f, 0.25f, 0.5f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 120;

        var emission = ps.emission;
        emission.rateOverTime = 12f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 18f;
        shape.radius = 0.8f;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(new Color(0.85f, 0.95f, 0.35f), 0f), new GradientColorKey(new Color(0.75f, 0.85f, 0.5f), 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.8f));

        ParticleSystemRenderer r = fx.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ps.Play();
    }

    static Material CreateFumesMaterial()
    {
        string path = Folder + "/ToxicFumes_Particles.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            Material src = null;
            foreach (ParticleSystemRenderer r in Object.FindObjectsByType<ParticleSystemRenderer>(FindObjectsInactive.Include))
                if (r.sharedMaterial != null && r.sharedMaterial.shader.name.Contains("Particle")) { src = r.sharedMaterial; break; }
            m = src != null ? new Material(src) : new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            AssetDatabase.CreateAsset(m, path);
        }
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

    static Material CreateEmissive(string name, Color color, float intensity)
    {
        Material m = CreateLit(name, color, 0f, 0.6f);
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; // sinon URP retire _EMISSION à l'import
        m.SetColor("_EmissionColor", color * intensity);
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>
    /// Emprise de la tour : lancers de rayons verticaux sur un collider temporaire,
    /// puis plus grand groupe connexe de cellules hautes (> 5 m) — la grue fine forme un petit groupe à part.
    /// </summary>
    static Bounds FindTowerBounds(GameObject building, out float groundY)
    {
        Bounds full = CombinedBounds(building);
        groundY = full.min.y + 0.1f;
        MeshCollider mc = building.AddComponent<MeshCollider>();
        Physics.SyncTransforms();
        const float step = 0.5f;
        int nx = Mathf.CeilToInt(full.size.x / step), nz = Mathf.CeilToInt(full.size.z / step);
        float[,] hgt = new float[nx, nz];
        float lot = full.min.y;
        for (int i = 0; i < nx; i++)
            for (int j = 0; j < nz; j++)
            {
                Vector3 o = new Vector3(full.min.x + (i + 0.5f) * step, full.max.y + 5f, full.min.z + (j + 0.5f) * step);
                RaycastHit hit;
                hgt[i, j] = mc.Raycast(new Ray(o, Vector3.down), out hit, full.size.y + 10f) ? hit.point.y : float.MinValue;
                if (hgt[i, j] > lot && hgt[i, j] < full.min.y + 5f) lot = hgt[i, j];
            }
        Object.DestroyImmediate(mc);
        groundY = lot + 0.02f;

        // plus grand groupe connexe de cellules > 5 m
        bool[,] seen = new bool[nx, nz];
        var best = new List<Vector2Int>();
        for (int i = 0; i < nx; i++)
            for (int j = 0; j < nz; j++)
            {
                if (seen[i, j] || hgt[i, j] < full.min.y + 5f) continue;
                var group = new List<Vector2Int>();
                var stack = new Stack<Vector2Int>();
                stack.Push(new Vector2Int(i, j)); seen[i, j] = true;
                while (stack.Count > 0)
                {
                    Vector2Int p = stack.Pop(); group.Add(p);
                    foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                    {
                        Vector2Int q = p + d;
                        if (q.x < 0 || q.y < 0 || q.x >= nx || q.y >= nz || seen[q.x, q.y] || hgt[q.x, q.y] < full.min.y + 5f) continue;
                        seen[q.x, q.y] = true; stack.Push(q);
                    }
                }
                if (group.Count > best.Count) best = group;
            }
        if (best.Count == 0) return full;

        float x0 = float.MaxValue, x1 = float.MinValue, z0 = float.MaxValue, z1 = float.MinValue, top = 0f;
        foreach (var p in best)
        {
            x0 = Mathf.Min(x0, full.min.x + p.x * step); x1 = Mathf.Max(x1, full.min.x + (p.x + 1) * step);
            z0 = Mathf.Min(z0, full.min.z + p.y * step); z1 = Mathf.Max(z1, full.min.z + (p.y + 1) * step);
            top = Mathf.Max(top, hgt[p.x, p.y]);
        }
        Bounds tower = new Bounds();
        tower.SetMinMax(new Vector3(x0, groundY, z0), new Vector3(x1, top, z1));
        return tower;
    }

    static Bounds CombinedBounds(GameObject go)
    {
        Renderer[] rs = go.GetComponentsInChildren<Renderer>();
        Bounds b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        return b;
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
