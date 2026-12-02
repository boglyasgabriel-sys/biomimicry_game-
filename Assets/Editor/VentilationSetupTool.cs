using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.IO;

/// <summary>
/// Outil éditeur : prépare le quiz Ventilation dans City_Summer (même modèle que flooding / traffic).
/// Menu : Biomimicry > Setup Ventilation (City_Summer)
/// Rue étroite = pièces de route two-lane-linear-road-piece_8 (4), (5) et (6).
///  - QuizBuildings/ventilation/Ventilation : QuizTrigger (copie du trigger glare) au-dessus de la rue
///  - withVentilation (actif) : brume chaude jaune-orangé stagnante + murets droits aux entrées de la rue
///  - withoutVentilation (désactivé) : déflecteurs en spirale (coquillage) le long des façades et arches
///    spiralées au-dessus de la rue + filets d'air frais rapides qui traversent la rue de bout en bout
///  - VentilationReplacer sur QuizBuildings/ventilation, relié au QuizManager
/// Relançable sans risque.
/// </summary>
public static class VentilationSetupTool
{
    const string ScenePath = "Assets/Scenes/City_Summer.unity";
    const string Folder = "Assets/materials/Ventilation";
    static readonly string[] RoadPieces =
    {
        "two-lane-linear-road-piece_8 (4)", "two-lane-linear-road-piece_8 (5)", "two-lane-linear-road-piece_8 (6)"
    };

    [MenuItem("Biomimicry/Setup Ventilation (City_Summer)")]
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
        if (EditorApplication.isPlaying) return "Ventilation setup : quitte le Play mode avant de lancer l'outil.";
        var scene = EditorSceneManager.GetActiveScene();

        GameObject quizBuildings = GameObject.Find("QuizBuildings");
        if (quizBuildings == null) return "Ventilation setup : QuizBuildings introuvable.";

        // --- Emprise de la rue -------------------------------------------------------------
        Bounds street = new Bounds();
        bool found = false;
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude))
            if (System.Array.IndexOf(RoadPieces, t.name) >= 0)
            {
                Renderer r = t.GetComponentInChildren<Renderer>();
                if (r == null) continue;
                if (!found) { street = r.bounds; found = true; } else street.Encapsulate(r.bounds);
            }
        if (!found) return "Ventilation setup : pièces de route introuvables.";

        // Rue orientée selon Z (pièces non tournées) : on travaille avec x = travers, z = longueur
        bool alongZ = street.size.z >= street.size.x;
        float cx = street.center.x, cz = street.center.z, gy = street.max.y;
        float halfW = (alongZ ? street.size.x : street.size.z) * 0.5f;
        float len = alongZ ? street.size.z : street.size.x;
        // Convertit (travers, hauteur, long) en position monde
        System.Func<float, float, float, Vector3> P = (u, y, v) =>
            alongZ ? new Vector3(cx + u, gy + y, cz + v) : new Vector3(cx + v, gy + y, cz + u);
        Vector3 along = alongZ ? Vector3.forward : Vector3.right;
        Vector3 across = alongZ ? Vector3.right : Vector3.forward;

        // --- Conteneurs ----------------------------------------------------------------
        Transform root = quizBuildings.transform.Find("ventilation");
        if (root == null)
        {
            GameObject v = new GameObject("ventilation");
            Undo.RegisterCreatedObjectUndo(v, "ventilation");
            v.transform.SetParent(quizBuildings.transform, false);
            root = v.transform;
        }
        foreach (string n in new[] { "withVentilation", "withoutVentilation", "Ventilation" })
        {
            Transform old = root.Find(n);
            if (old != null) Object.DestroyImmediate(old.gameObject);
        }

        EnsureFolder(Folder);
        Material concrete = CreateLit("Wall_Concrete", new Color(0.62f, 0.60f, 0.57f), 0f, 0.1f);
        Material sand = CreateLit("Shell_Sand", new Color(0.95f, 0.87f, 0.70f), 0f, 0.35f);
        Material particles = CreateParticleMaterial();
        Mesh spiralMesh = SaveMesh(BuildShellSpiral(), "ShellSpiral_Mesh");
        Mesh archMesh = SaveMesh(BuildSpiralArch(halfW - 0.6f), "SpiralArch_Mesh");

        // --- withVentilation ------------------------------------------------------------
        GameObject withV = Child("withVentilation", root);

        GameObject haze = new GameObject("StagnantHeatHaze");
        haze.transform.SetParent(withV.transform, false);
        haze.transform.position = P(0f, 3f, 0f);
        haze.transform.rotation = Quaternion.LookRotation(along);
        AddHaze(haze, new Vector3((halfW - 1f) * 2f, 5f, len - 4f), particles);

        GameObject walls = Child("BlockingWalls", withV.transform);
        foreach (float end in new[] { -len * 0.5f + 1.5f, len * 0.5f - 1.5f })
        {
            // deux murets droits décalés qui ferment presque l'entrée de la rue
            Block(walls.transform, "Wall", P(-halfW * 0.45f, 1.1f, end), new Vector3(halfW * 0.9f, 2.2f, 0.6f), Quaternion.LookRotation(along), concrete);
            Block(walls.transform, "Wall", P(halfW * 0.45f, 1.1f, end + Mathf.Sign(-end) * 1.4f), new Vector3(halfW * 0.9f, 2.2f, 0.6f), Quaternion.LookRotation(along), concrete);
            Block(walls.transform, "Wall_Low", P(0f, 0.6f, end + Mathf.Sign(-end) * 0.7f), new Vector3(1.6f, 1.2f, 0.6f), Quaternion.LookRotation(along), concrete);
        }

        // --- withoutVentilation -----------------------------------------------------------
        GameObject withoutV = Child("withoutVentilation", root);
        GameObject spirals = Child("ShellSpirals", withoutV.transform);
        int spiralCount = 0;
        int slots = Mathf.Max(2, Mathf.RoundToInt(len / 8f));
        for (int i = 0; i < slots; i++)
        {
            float v = Mathf.Lerp(-len * 0.5f + 4f, len * 0.5f - 4f, slots == 1 ? 0.5f : i / (float)(slots - 1));
            for (int side = -1; side <= 1; side += 2)
            {
                float h = (i % 2 == 0) ? 5.5f : 8.5f;
                // spirale plaquée contre la façade, ouverte vers le flux d'air
                Quaternion rot = Quaternion.LookRotation(across * side, Vector3.up) * Quaternion.Euler(0, 0, side * 90f);
                MeshObject(spirals.transform, "ShellSpiral", spiralMesh, P(side * (halfW - 0.3f), h, v), rot, Vector3.one * 1.1f, sand);
                spiralCount++;
            }
        }
        GameObject arches = Child("OverheadSpiralArches", withoutV.transform);
        for (int i = 0; i < 3; i++)
        {
            float v = Mathf.Lerp(-len * 0.32f, len * 0.32f, i / 2f);
            MeshObject(arches.transform, "SpiralArch", archMesh, P(0f, 7.5f, v), Quaternion.LookRotation(along), Vector3.one, sand);
        }

        GameObject air = new GameObject("FreshAirStreams");
        air.transform.SetParent(withoutV.transform, false);
        air.transform.position = P(0f, 4.5f, -len * 0.5f + 0.5f);
        air.transform.rotation = Quaternion.LookRotation(along);
        AddAirStreams(air, new Vector3((halfW - 0.8f) * 2f, 7f, 0.5f), len, particles, 70f);
        // filets supplémentaires qui sortent des arches spiralées
        for (int i = 0; i < 3; i++)
        {
            GameObject a = new GameObject("ArchAirStream_" + i);
            a.transform.SetParent(air.transform, true);
            float v = Mathf.Lerp(-len * 0.32f, len * 0.32f, i / 2f);
            a.transform.position = P(0f, 9.5f, v);
            a.transform.rotation = Quaternion.LookRotation(along + Vector3.down * 0.25f);
            AddAirStreams(a, new Vector3(halfW * 1.4f, 2f, 0.3f), len * 0.6f, particles, 25f);
        }
        withoutV.SetActive(false);

        // --- QuizTrigger "Ventilation" (copie du trigger glare) -------------------------------
        Transform template = FindDeep(quizBuildings.transform, "glare");
        string trigInfo = "! trigger glare introuvable : crée le trigger Ventilation à la main";
        if (template != null)
        {
            GameObject trig = Object.Instantiate(template.gameObject, root);
            trig.name = "Ventilation";
            trig.SetActive(true);
            trig.transform.position = P(0f, 15f, 0f);
            trig.transform.rotation = template.rotation;
            QuizTrigger qt = trig.GetComponent<QuizTrigger>();
            qt.customQuestionID = "Ventilation";
            EditorUtility.SetDirty(qt);
            trigInfo = "trigger Ventilation @" + trig.transform.position;
        }

        // --- VentilationReplacer + QuizManager --------------------------------------------
        VentilationReplacer replacer = root.GetComponent<VentilationReplacer>();
        if (replacer == null) replacer = Undo.AddComponent<VentilationReplacer>(root.gameObject);
        replacer.withVentilation = withV;
        replacer.withoutVentilation = withoutV;
        replacer.isReplaced = false;
        EditorUtility.SetDirty(replacer);

        QuizManager qm = Object.FindAnyObjectByType<QuizManager>(FindObjectsInactive.Include);
        if (qm != null) { qm.ventilationReplacer = replacer; EditorUtility.SetDirty(qm); }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "Ventilation setup OK : rue " + street.size + ", " + spiralCount + " spirales + 3 arches, " + trigInfo +
               (qm == null ? "\n  ! QuizManager introuvable" : "");
    }

    // --- Géométrie "coquillage" -------------------------------------------------------------

    /// <summary>Tube qui suit une spirale logarithmique (r = a·e^(bθ)) avec une légère avance hélicoïdale.</summary>
    static Mesh BuildShellSpiral()
    {
        var path = new List<Vector3>();
        var radii = new List<float>();
        const int steps = 90;
        for (int i = 0; i <= steps; i++)
        {
            float th = i / (float)steps * Mathf.PI * 3f;
            float r = 0.3f * Mathf.Exp(0.2f * th);
            path.Add(new Vector3(Mathf.Cos(th) * r, Mathf.Sin(th) * r, th * 0.1f));
            radii.Add(0.05f + 0.12f * r);
        }
        return BuildTube(path, radii, 12, "ShellSpiral");
    }

    /// <summary>Arche au-dessus de la rue dont l'extrémité s'enroule en spirale comme une coquille.</summary>
    static Mesh BuildSpiralArch(float halfSpan)
    {
        var path = new List<Vector3>();
        var radii = new List<float>();
        // arc principal d'un côté à l'autre de la rue
        const int arcSteps = 40;
        for (int i = 0; i <= arcSteps; i++)
        {
            float a = Mathf.PI * (1f - i / (float)arcSteps); // de gauche (π) à droite (0)
            path.Add(new Vector3(Mathf.Cos(a) * halfSpan, Mathf.Sin(a) * halfSpan * 0.55f, 0f));
            radii.Add(Mathf.Lerp(0.18f, 0.32f, i / (float)arcSteps));
        }
        // enroulement final vers l'intérieur (spirale décroissante)
        Vector3 end = path[path.Count - 1];
        const int curlSteps = 30;
        for (int i = 1; i <= curlSteps; i++)
        {
            float th = i / (float)curlSteps * Mathf.PI * 1.8f;
            float r = 1.4f * Mathf.Exp(-0.35f * th);
            path.Add(end + new Vector3(-1.4f + Mathf.Cos(th) * r, -Mathf.Sin(th) * r, 0f));
            radii.Add(Mathf.Lerp(0.32f, 0.12f, i / (float)curlSteps));
        }
        return BuildTube(path, radii, 12, "SpiralArch");
    }

    static Mesh BuildTube(List<Vector3> path, List<float> radii, int sides, string name)
    {
        var verts = new List<Vector3>();
        var normals = new List<Vector3>();
        var tris = new List<int>();
        Vector3 prevN = Vector3.up;
        for (int i = 0; i < path.Count; i++)
        {
            Vector3 tangent = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
            Vector3 n = Vector3.Cross(tangent, Vector3.Cross(prevN, tangent)).normalized;
            if (n.sqrMagnitude < 0.01f) n = Vector3.Cross(tangent, Vector3.right).normalized;
            prevN = n;
            Vector3 bn = Vector3.Cross(tangent, n);
            for (int s = 0; s < sides; s++)
            {
                float a = s / (float)sides * Mathf.PI * 2f;
                Vector3 dir = n * Mathf.Cos(a) + bn * Mathf.Sin(a);
                verts.Add(path[i] + dir * radii[i]);
                normals.Add(dir);
            }
        }
        for (int i = 0; i < path.Count - 1; i++)
            for (int s = 0; s < sides; s++)
            {
                int a = i * sides + s, b = i * sides + (s + 1) % sides;
                int c = a + sides, d = b + sides;
                tris.AddRange(new[] { a, b, c, b, d, c }); // faces orientées vers l'extérieur du tube
            }
        Mesh m = new Mesh { name = name };
        m.SetVertices(verts);
        m.SetNormals(normals);
        m.SetTriangles(tris, 0);
        m.RecalculateBounds();
        return m;
    }

    static Mesh SaveMesh(Mesh m, string name)
    {
        string path = Folder + "/" + name + ".asset";
        if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null) AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    // --- Particules ------------------------------------------------------------------------

    /// <summary>Brume chaude jaune-orangé qui stagne (très lente) dans la rue.</summary>
    static void AddHaze(GameObject go, Vector3 area, Material mat)
    {
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true;
        main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(7f, 10f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.12f);
        main.startSize = new ParticleSystem.MinMaxCurve(4f, 7f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.78f, 0.3f, 0.35f), new Color(1f, 0.6f, 0.2f, 0.3f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 300;

        var emission = ps.emission;
        emission.rateOverTime = 28f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = area;

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.15f;
        noise.frequency = 0.25f;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.8f, 0.35f), 0f), new GradientColorKey(new Color(1f, 0.6f, 0.2f), 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ps.Play();
    }

    /// <summary>Filets d'air frais bleu clair / blanc, rapides et étirés, qui traversent la rue.</summary>
    static void AddAirStreams(GameObject go, Vector3 area, float distance, Material mat, float rate)
    {
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true;
        main.prewarm = true;
        float speed = 12f;
        main.startLifetime = distance / speed;
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.9f, speed * 1.1f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.4f, 0.7f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.55f, 0.85f, 1f, 1f), new Color(0.9f, 0.97f, 1f, 1f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 600;

        var emission = ps.emission;
        emission.rateOverTime = rate;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = area;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(new Color(0.55f, 0.85f, 1f), 0f), new GradientColorKey(new Color(0.9f, 0.97f, 1f), 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(1f, 0.85f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.lengthScale = 6f;
        r.velocityScale = 0.05f;
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ps.Play();
    }

    static Material CreateParticleMaterial()
    {
        string path = Folder + "/Ventilation_Particles.mat";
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

    // --- Utilitaires -----------------------------------------------------------------------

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

    static void MeshObject(Transform parent, string name, Mesh mesh, Vector3 pos, Quaternion rot, Vector3 scale, Material mat)
    {
        GameObject go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, true);
        go.transform.SetPositionAndRotation(pos, rot);
        go.transform.localScale = scale;
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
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
