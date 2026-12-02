using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.IO;

/// <summary>
/// Outil éditeur : prépare le quiz WindowStrikes dans City_Summer (même modèle que flooding / traffic).
/// Menu : Biomimicry > Setup Window Strikes (City_Summer)
/// Bâtiment = le grand cb-apartment-J (2) de modifJeys (l'autre, plus petit, sert à UrbanHeat).
///  - QuizBuildings/windowStrikes/WindowStrikes : QuizTrigger (copie du trigger glare) à côté de l'immeuble
///  - withWindowStrikes (actif) : plumes qui s'éparpillent devant les vitres + amas de plumes au pied
///  - withoutWindowStrikes (désactivé) : film à motifs de toile d'araignée sur les façades
///    + oiseaux qui tournent à distance autour de l'immeuble (BirdOrbit)
///  - WindowStrikesReplacer sur QuizBuildings/windowStrikes, relié au QuizManager
/// Relançable sans risque.
/// </summary>
public static class WindowStrikesSetupTool
{
    const string ScenePath = "Assets/Scenes/City_Summer.unity";
    const string BuildingName = "cb-apartment-J (2)";
    const string Folder = "Assets/materials/WindowStrikes";
    const string WebTexPath = Folder + "/SpiderWeb.png";
    const float WebTile = 3.5f; // taille d'un motif de toile dans le monde (m)

    [MenuItem("Biomimicry/Setup Window Strikes (City_Summer)")]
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
        if (EditorApplication.isPlaying) return "WindowStrikes setup : quitte le Play mode avant de lancer l'outil.";
        var scene = EditorSceneManager.GetActiveScene();
        GameObject quizBuildings = GameObject.Find("QuizBuildings");
        if (quizBuildings == null) return "WindowStrikes setup : QuizBuildings introuvable.";

        // Le plus grand des immeubles portant ce nom (hors zone UrbanHeat)
        GameObject building = null; float bestH = 0f;
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude))
        {
            if (t.name != BuildingName) continue;
            Renderer r = t.GetComponent<Renderer>();
            if (r != null && r.bounds.size.y > bestH) { bestH = r.bounds.size.y; building = t.gameObject; }
        }
        if (building == null) return "WindowStrikes setup : " + BuildingName + " introuvable.";
        Bounds b = building.GetComponent<Renderer>().bounds;
        float groundY = building.transform.position.y > b.min.y ? building.transform.position.y : b.min.y;
        groundY = Mathf.Max(groundY, 0.1f);

        // --- Conteneurs ----------------------------------------------------------------
        Transform root = quizBuildings.transform.Find("windowStrikes");
        if (root == null)
        {
            GameObject w = new GameObject("windowStrikes");
            Undo.RegisterCreatedObjectUndo(w, "windowStrikes");
            w.transform.SetParent(quizBuildings.transform, false);
            root = w.transform;
        }
        foreach (string n in new[] { "withWindowStrikes", "withoutWindowStrikes", "WindowStrikes" })
        {
            Transform old = root.Find(n);
            if (old != null) Object.DestroyImmediate(old.gameObject);
        }

        EnsureFolder(Folder);
        Material featherMat = CreateLit("Feather_White", new Color(0.95f, 0.95f, 0.93f), 0f, 0.15f);
        Material featherGrey = CreateLit("Feather_Grey", new Color(0.62f, 0.63f, 0.66f), 0f, 0.15f);
        Material birdMat = CreateLit("Bird_Silhouette", new Color(0.12f, 0.13f, 0.16f), 0f, 0.2f);
        Material particleMat = CreateParticleMaterial();
        Material webMat = CreateWebMaterial(CreateWebTexture());

        Vector3 c = b.center;
        // (point au pied de la façade, normale extérieure, largeur de la façade)
        var faces = new List<(Vector3 basePos, Vector3 normal, float width)>
        {
            (new Vector3(b.min.x, groundY, c.z), Vector3.left,    b.size.z),
            (new Vector3(b.max.x, groundY, c.z), Vector3.right,   b.size.z),
            (new Vector3(c.x, groundY, b.min.z), Vector3.back,    b.size.x),
            (new Vector3(c.x, groundY, b.max.z), Vector3.forward, b.size.x),
        };

        // --- withWindowStrikes ----------------------------------------------------------
        GameObject withW = Child("withWindowStrikes", root);
        GameObject feathers = Child("FeatherBursts", withW.transform);
        GameObject piles = Child("FeatherPiles", withW.transform);
        var rng = new System.Random(5);
        foreach (var f in faces)
        {
            Quaternion rot = Quaternion.LookRotation(f.normal);
            Vector3 p = f.basePos + f.normal * 0.6f + Vector3.up * (b.size.y * 0.55f);
            AddFeathers(feathers.transform, "Feathers", p, rot, new Vector3(f.width * 0.9f, b.size.y * 0.7f, 0.2f), particleMat);

            // amas de plumes au pied de la façade
            Vector3 side = Vector3.Cross(Vector3.up, f.normal);
            for (int k = 0; k < 3; k++)
            {
                Vector3 pc = f.basePos + f.normal * (1.2f + (float)rng.NextDouble()) + side * ((k - 1) * f.width * 0.3f);
                for (int j = 0; j < 7; j++)
                {
                    Vector3 off = new Vector3((float)rng.NextDouble() - 0.5f, 0f, (float)rng.NextDouble() - 0.5f) * 1.2f;
                    float len = 0.7f + (float)rng.NextDouble() * 0.5f;
                    Primitive(piles.transform, PrimitiveType.Sphere, "Feather", pc + off * 1.5f + Vector3.up * 0.06f,
                              new Vector3(len * 0.35f, 0.08f, len), Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 20f),
                              j % 3 == 0 ? featherGrey : featherMat);
                }
            }
        }

        // --- withoutWindowStrikes -------------------------------------------------------
        GameObject withoutW = Child("withoutWindowStrikes", root);
        GameObject film = new GameObject("SpiderWebPattern", typeof(MeshFilter), typeof(MeshRenderer));
        film.transform.SetParent(withoutW.transform, false);
        film.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        Mesh shell = BuildFacadeShell(b, groundY);
        string meshPath = Folder + "/SpiderWebFilm_Mesh.asset";
        if (AssetDatabase.LoadAssetAtPath<Mesh>(meshPath) != null) AssetDatabase.DeleteAsset(meshPath);
        AssetDatabase.CreateAsset(shell, meshPath);
        film.GetComponent<MeshFilter>().sharedMesh = shell;
        MeshRenderer fr = film.GetComponent<MeshRenderer>();
        fr.sharedMaterial = webMat;
        fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        GameObject birds = Child("BirdsAvoidingBuilding", withoutW.transform);
        float radius = Mathf.Max(b.extents.x, b.extents.z) + 12f;
        for (int i = 0; i < 6; i++)
        {
            GameObject bird = BuildBird(birds.transform, "Bird_" + i, birdMat, out Transform lw, out Transform rw);
            BirdOrbit orbit = bird.AddComponent<BirdOrbit>();
            orbit.center = new Vector3(c.x, groundY, c.z);
            orbit.radius = radius + (i % 3) * 3f;
            orbit.height = b.size.y * (0.45f + 0.12f * (i % 4));
            orbit.angularSpeed = (i % 2 == 0 ? 1f : -1f) * (18f + i * 2f);
            orbit.startAngle = i * 60f;
            orbit.leftWing = lw; orbit.rightWing = rw;
            // position de départ visible dans l'éditeur
            float a = orbit.startAngle * Mathf.Deg2Rad;
            bird.transform.position = orbit.center + new Vector3(Mathf.Cos(a) * orbit.radius, orbit.height, Mathf.Sin(a) * orbit.radius);
        }
        withoutW.SetActive(false);

        // --- QuizTrigger "WindowStrikes" (copie du trigger glare) -------------------------
        Transform template = FindDeep(quizBuildings.transform, "glare");
        string trigInfo = "! trigger glare introuvable : crée le trigger WindowStrikes à la main";
        if (template != null)
        {
            GameObject trig = Object.Instantiate(template.gameObject, root);
            trig.name = "WindowStrikes";
            trig.SetActive(true);
            trig.transform.position = new Vector3(b.min.x - 3f, b.max.y - 2f, c.z);
            trig.transform.rotation = template.rotation;
            QuizTrigger qt = trig.GetComponent<QuizTrigger>();
            qt.customQuestionID = "WindowStrikes";
            EditorUtility.SetDirty(qt);
            trigInfo = "trigger WindowStrikes @" + trig.transform.position;
        }

        // --- WindowStrikesReplacer + QuizManager ------------------------------------------
        WindowStrikesReplacer replacer = root.GetComponent<WindowStrikesReplacer>();
        if (replacer == null) replacer = Undo.AddComponent<WindowStrikesReplacer>(root.gameObject);
        replacer.withWindowStrikes = withW;
        replacer.withoutWindowStrikes = withoutW;
        replacer.isReplaced = false;
        EditorUtility.SetDirty(replacer);

        QuizManager qm = Object.FindAnyObjectByType<QuizManager>(FindObjectsInactive.Include);
        if (qm != null) { qm.windowStrikesReplacer = replacer; EditorUtility.SetDirty(qm); }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "WindowStrikes setup OK : immeuble " + building.name + " bounds=" + b + ", " + trigInfo + (qm == null ? "\n  ! QuizManager introuvable" : "");
    }

    // --- Oiseau low-poly -------------------------------------------------------------------

    static GameObject BuildBird(Transform parent, string name, Material mat, out Transform leftWing, out Transform rightWing)
    {
        GameObject bird = new GameObject(name);
        bird.transform.SetParent(parent, false);
        Primitive(bird.transform, PrimitiveType.Cube, "Body", Vector3.zero, new Vector3(0.28f, 0.22f, 0.9f), Quaternion.identity, mat, true);
        Primitive(bird.transform, PrimitiveType.Cube, "Tail", new Vector3(0f, 0.02f, -0.55f), new Vector3(0.35f, 0.04f, 0.3f), Quaternion.identity, mat, true);
        leftWing = new GameObject("LeftWingPivot").transform;
        leftWing.SetParent(bird.transform, false);
        leftWing.localPosition = new Vector3(-0.14f, 0.05f, 0.05f);
        Primitive(leftWing, PrimitiveType.Cube, "LeftWing", new Vector3(-0.55f, 0f, 0f), new Vector3(1.1f, 0.03f, 0.45f), Quaternion.Euler(0f, 12f, 0f), mat, true);
        rightWing = new GameObject("RightWingPivot").transform;
        rightWing.SetParent(bird.transform, false);
        rightWing.localPosition = new Vector3(0.14f, 0.05f, 0.05f);
        Primitive(rightWing, PrimitiveType.Cube, "RightWing", new Vector3(0.55f, 0f, 0f), new Vector3(1.1f, 0.03f, 0.45f), Quaternion.Euler(0f, -12f, 0f), mat, true);
        bird.transform.localScale = Vector3.one * 1.3f;
        return bird;
    }

    // --- Film "toile d'araignée" -----------------------------------------------------------

    /// <summary>4 faces verticales juste devant les façades, UV à l'échelle du monde.</summary>
    static Mesh BuildFacadeShell(Bounds b, float groundY)
    {
        const float off = 0.08f;
        float x0 = b.min.x - off, x1 = b.max.x + off, z0 = b.min.z - off, z1 = b.max.z + off;
        float y0 = groundY + 2.5f, y1 = b.max.y - 0.6f;
        var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var normals = new List<Vector3>(); var tris = new List<int>();
        var faces = new[]
        {
            (new Vector3(x0, 0, z0), new Vector3(x1, 0, z0), Vector3.back),
            (new Vector3(x1, 0, z0), new Vector3(x1, 0, z1), Vector3.right),
            (new Vector3(x1, 0, z1), new Vector3(x0, 0, z1), Vector3.forward),
            (new Vector3(x0, 0, z1), new Vector3(x0, 0, z0), Vector3.left),
        };
        foreach (var f in faces)
        {
            float w = Vector3.Distance(f.Item1, f.Item2);
            int s = verts.Count;
            verts.Add(new Vector3(f.Item1.x, y0, f.Item1.z)); uvs.Add(new Vector2(0, y0 / WebTile));
            verts.Add(new Vector3(f.Item2.x, y0, f.Item2.z)); uvs.Add(new Vector2(w / WebTile, y0 / WebTile));
            verts.Add(new Vector3(f.Item2.x, y1, f.Item2.z)); uvs.Add(new Vector2(w / WebTile, y1 / WebTile));
            verts.Add(new Vector3(f.Item1.x, y1, f.Item1.z)); uvs.Add(new Vector2(0, y1 / WebTile));
            for (int k = 0; k < 4; k++) normals.Add(f.Item3);
            tris.AddRange(new[] { s, s + 2, s + 1, s, s + 3, s + 2 });
        }
        Mesh m = new Mesh { name = "SpiderWebFilm_Mesh" };
        m.SetVertices(verts); m.SetNormals(normals); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
        m.RecalculateBounds();
        return m;
    }

    /// <summary>Tuile raccordable : rayons + spirale polygonale d'une toile, reliée aux bords de la tuile.</summary>
    static Texture2D CreateWebTexture()
    {
        const int N = 512;
        Vector2 ctr = new Vector2(N * 0.5f, N * 0.5f);
        var segs = new List<(Vector2 a, Vector2 b, float w)>();
        const int spokes = 12;
        float maxR = N * 0.5f;
        // rayons jusqu'au bord de la tuile (raccord avec les tuiles voisines)
        for (int i = 0; i < spokes; i++)
        {
            float a = i * Mathf.PI * 2f / spokes + 0.13f;
            Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            float t = Mathf.Min(maxR / Mathf.Max(1e-3f, Mathf.Abs(d.x)), maxR / Mathf.Max(1e-3f, Mathf.Abs(d.y)));
            segs.Add((ctr, ctr + d * t, 3.2f));
        }
        // spirale de capture (anneaux polygonaux légèrement irréguliers)
        for (int ring = 1; ring <= 7; ring++)
        {
            float r = maxR * ring / 8f;
            for (int i = 0; i < spokes; i++)
            {
                float a0 = i * Mathf.PI * 2f / spokes + 0.13f, a1 = (i + 1) * Mathf.PI * 2f / spokes + 0.13f;
                float r0 = r * (1f + 0.04f * Mathf.Sin(i * 1.7f + ring)), r1 = r * (1f + 0.04f * Mathf.Sin((i + 1) * 1.7f + ring));
                segs.Add((ctr + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * r0, ctr + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * r1, 2.2f));
            }
        }
        // cadre de la tuile (fils d'amarrage)
        segs.Add((new Vector2(0, 0), new Vector2(N, 0), 2.6f));
        segs.Add((new Vector2(0, 0), new Vector2(0, N), 2.6f));

        var tex = new Texture2D(N, N, TextureFormat.RGBA32, true);
        var px = new Color[N * N];
        Color line = new Color(0.86f, 0.95f, 1f, 1f);
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                float a = 0f;
                foreach (var s in segs)
                {
                    float d = DistToSegment(p, s.a, s.b);
                    float v = Mathf.Clamp01(1f - (d - s.w * 0.5f));
                    if (v > a) a = v;
                }
                // couleur uniquement sur les fils : la lueur (EmissionMap) ne teinte pas le reste de la façade
                px[y * N + x] = new Color(line.r * a, line.g * a, line.b * a, a * 0.95f);
            }
        tex.SetPixels(px);
        tex.Apply();
        File.WriteAllBytes(WebTexPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(WebTexPath, ImportAssetOptions.ForceUpdate);
        var imp = (TextureImporter)AssetImporter.GetAtPath(WebTexPath);
        imp.alphaIsTransparency = true; imp.wrapMode = TextureWrapMode.Repeat; imp.mipmapEnabled = true; imp.anisoLevel = 8;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(WebTexPath);
    }

    static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
        return Vector2.Distance(p, a + ab * t);
    }

    static Material CreateWebMaterial(Texture2D tex)
    {
        Material m = CreateLit("SpiderWeb_Film", Color.white, 0f, 0.3f);
        m.SetTexture("_BaseMap", tex);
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
        // légère lueur blanc-bleuté (motif réfléchissant les UV, visible des oiseaux)
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; // sinon URP retire _EMISSION à l'import
        m.EnableKeyword("_EMISSION");
        m.SetTexture("_EmissionMap", tex);
        m.SetColor("_EmissionColor", new Color(0.55f, 0.75f, 1f) * 0.6f);
        EditorUtility.SetDirty(m);
        return m;
    }

    // --- Particules ------------------------------------------------------------------------

    /// <summary>Petites plumes blanches/grises qui s'éparpillent devant la façade puis retombent lentement.</summary>
    static void AddFeathers(Transform parent, string name, Vector3 pos, Quaternion rot, Vector3 area, Material mat)
    {
        GameObject fx = new GameObject(name);
        fx.transform.SetParent(parent, false);
        fx.transform.SetPositionAndRotation(pos, rot);
        ParticleSystem ps = fx.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true; main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 7f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.4f);
        main.startSize3D = true;
        main.startSizeX = new ParticleSystem.MinMaxCurve(0.3f, 0.5f);
        main.startSizeY = new ParticleSystem.MinMaxCurve(0.8f, 1.3f);
        main.startSizeZ = 1f;
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 1f, 1f), new Color(0.7f, 0.72f, 0.75f, 1f));
        main.gravityModifier = 0.04f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 120;
        var em = ps.emission; em.rateOverTime = 10f;
        // petites "explosions" de plumes à chaque collision
        em.SetBursts(new[] { new ParticleSystem.Burst(0.5f, 14, 20, 0, 2.2f) });
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = area;
        var rot2 = ps.rotationOverLifetime; rot2.enabled = true; rot2.z = new ParticleSystem.MinMaxCurve(-2f, 2f);
        var noise = ps.noise; noise.enabled = true; noise.strength = 0.5f; noise.frequency = 0.6f;
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        ParticleSystemRenderer r = fx.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ps.Play();
    }

    static Material CreateParticleMaterial()
    {
        string path = Folder + "/Feather_Particles.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            AssetDatabase.CreateAsset(m, path);
        }
        // pas de texture : petites ellipses blanches pleines (plumes)
        m.SetTexture("_BaseMap", AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd"));
        m.SetFloat("_Surface", 1f);
        if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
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

    static void Primitive(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 size, Quaternion rot, Material mat, bool local = false)
    {
        GameObject s = GameObject.CreatePrimitive(type);
        s.name = name;
        Object.DestroyImmediate(s.GetComponent<Collider>());
        s.transform.SetParent(parent, !local);
        if (local) { s.transform.localPosition = pos; s.transform.localRotation = rot; }
        else s.transform.SetPositionAndRotation(pos, rot);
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
