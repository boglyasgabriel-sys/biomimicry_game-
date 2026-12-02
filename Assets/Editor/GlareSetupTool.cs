using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

/// <summary>
/// Outil éditeur : prépare la solution du quiz Glare dans City_Summer.
/// Menu : Biomimicry > Setup Glare (City_Summer)
///  - génère une texture d'alvéoles hexagonales sombres (raccordable) + un matériau transparent
///  - crée un fin film hexagonal autour des façades de cb-apartment-F (MothEyeHexFilm, désactivé)
///  - crée une version anti-reflet du matériau des vitres
///  - ajoute et remplit un GlareReplacer, puis le relie au QuizManager
/// Relançable sans risque : les anciens objets générés sont remplacés.
/// </summary>
public static class GlareSetupTool
{
    const string ScenePath = "Assets/Scenes/City_Summer.unity";
    const string Folder = "Assets/materials/Glare";
    const string TexturePath = Folder + "/HexMothEye.png";

    // Taille d'une tuile de texture dans le monde (hexagones "pointe en haut" : hauteur = largeur * √3)
    const float TileWorldWidth = 0.9f;

    [MenuItem("Biomimicry/Setup Glare (City_Summer)")]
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
        if (EditorApplication.isPlaying) return "Glare setup : quitte le Play mode avant de lancer l'outil.";
        var scene = EditorSceneManager.GetActiveScene();
        GameObject quizBuildings = GameObject.Find("QuizBuildings");
        if (quizBuildings == null) return "Glare setup : QuizBuildings introuvable.";

        Transform reflet = FindDeep(quizBuildings.transform, "Reflet");
        Transform building = FindDeep(quizBuildings.transform, "cb-apartment-F");
        if (reflet == null || building == null) return "Glare setup : Reflet ou cb-apartment-F introuvable sous QuizBuildings.";
        MeshRenderer buildingRenderer = building.GetComponent<MeshRenderer>();

        EnsureFolder(Folder);

        // --- 1. Texture + matériau du film hexagonal ---------------------------------
        Texture2D hexTex = CreateHexTexture();
        Material hexMat = CreateTransparentMaterial("MothEye_HexFilm", hexTex);

        // --- 2. Vitres anti-reflet -------------------------------------------------------
        int windowIndex = 1;
        Material[] mats = buildingRenderer.sharedMaterials;
        for (int i = 0; i < mats.Length; i++)
            if (mats[i] != null && mats[i].name.ToLower().Contains("window")) { windowIndex = i; break; }
        Material antiReflect = CreateAntiReflectGlass(mats[Mathf.Clamp(windowIndex, 0, mats.Length - 1)]);

        // --- 3. Film hexagonal autour des façades -----------------------------------------
        Transform old = building.parent.Find("MothEyeHexFilm");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        Bounds b = buildingRenderer.bounds;
        GameObject film = new GameObject("MothEyeHexFilm", typeof(MeshFilter), typeof(MeshRenderer));
        Undo.RegisterCreatedObjectUndo(film, "Moth Eye Hex Film");
        film.transform.SetParent(building.parent, false);
        film.transform.position = b.center;
        film.transform.rotation = Quaternion.identity;
        Mesh shell = BuildFacadeShell(b);
        string meshPath = Folder + "/MothEyeHexFilm_Mesh.asset";
        if (AssetDatabase.LoadAssetAtPath<Mesh>(meshPath) != null) AssetDatabase.DeleteAsset(meshPath);
        AssetDatabase.CreateAsset(shell, meshPath);
        film.GetComponent<MeshFilter>().sharedMesh = shell;
        MeshRenderer filmRenderer = film.GetComponent<MeshRenderer>();
        filmRenderer.sharedMaterial = hexMat;
        filmRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        film.SetActive(false);

        // --- 4. GlareReplacer + QuizManager ----------------------------------------------
        GameObject host = building.parent.gameObject; // "reflets"
        GlareReplacer replacer = host.GetComponent<GlareReplacer>();
        if (replacer == null) replacer = Undo.AddComponent<GlareReplacer>(host);
        replacer.reflection = reflet.gameObject;
        replacer.hexPattern = film;
        replacer.targetBuilding = buildingRenderer;
        replacer.windowMaterialIndex = windowIndex;
        replacer.antiReflectGlass = antiReflect;
        replacer.isApplied = false;
        EditorUtility.SetDirty(replacer);

        string qmInfo = "";
        QuizManager qm = Object.FindAnyObjectByType<QuizManager>(FindObjectsInactive.Include);
        if (qm != null) { qm.glareReplacer = replacer; EditorUtility.SetDirty(qm); }
        else qmInfo = "\n  ! QuizManager introuvable : assigne glareReplacer à la main.";

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "Glare setup OK : film hexagonal sur " + building.name + ", vitres (slot " + windowIndex + ") -> " + antiReflect.name + qmInfo;
    }

    // ---------------------------------------------------------------------------------

    /// <summary>4 faces verticales légèrement à l'extérieur du bâtiment, UV à l'échelle du monde.</summary>
    static Mesh BuildFacadeShell(Bounds b)
    {
        const float offset = 0.06f;
        float hx = b.extents.x + offset, hz = b.extents.z + offset;
        float yMin = -b.extents.y + b.size.y * 0.08f;   // laisse le rez-de-chaussée dégagé
        float yMax = b.extents.y - b.size.y * 0.03f;     // et le haut de la toiture
        float tileW = TileWorldWidth, tileH = TileWorldWidth * Mathf.Sqrt(3f);

        var verts = new System.Collections.Generic.List<Vector3>();
        var uvs = new System.Collections.Generic.List<Vector2>();
        var normals = new System.Collections.Generic.List<Vector3>();
        var tris = new System.Collections.Generic.List<int>();

        // (coin gauche, coin droit, normale) pour chaque façade, vus de l'extérieur
        Vector3[,] faces =
        {
            { new Vector3(-hx, 0, -hz), new Vector3( hx, 0, -hz), Vector3.back },
            { new Vector3( hx, 0, -hz), new Vector3( hx, 0,  hz), Vector3.right },
            { new Vector3( hx, 0,  hz), new Vector3(-hx, 0,  hz), Vector3.forward },
            { new Vector3(-hx, 0,  hz), new Vector3(-hx, 0, -hz), Vector3.left },
        };
        for (int f = 0; f < 4; f++)
        {
            Vector3 l = faces[f, 0], r = faces[f, 1], n = faces[f, 2];
            float width = Vector3.Distance(l, r);
            int s = verts.Count;
            verts.Add(new Vector3(l.x, yMin, l.z)); uvs.Add(new Vector2(0, yMin / tileH));
            verts.Add(new Vector3(r.x, yMin, r.z)); uvs.Add(new Vector2(width / tileW, yMin / tileH));
            verts.Add(new Vector3(r.x, yMax, r.z)); uvs.Add(new Vector2(width / tileW, yMax / tileH));
            verts.Add(new Vector3(l.x, yMax, l.z)); uvs.Add(new Vector2(0, yMax / tileH));
            for (int k = 0; k < 4; k++) normals.Add(n);
            tris.AddRange(new[] { s, s + 2, s + 1, s, s + 3, s + 2 });
        }

        Mesh m = new Mesh { name = "MothEyeHexFilm_Mesh" };
        m.SetVertices(verts);
        m.SetNormals(normals);
        m.SetUVs(0, uvs);
        m.SetTriangles(tris, 0);
        m.RecalculateBounds();
        return m;
    }

    /// <summary>Tuile raccordable d'hexagones "pointe en haut" : traits sombres, alvéoles presque transparentes.</summary>
    static Texture2D CreateHexTexture()
    {
        const int w = 256;
        int h = Mathf.RoundToInt(w * Mathf.Sqrt(3f)); // 443
        float r = w / Mathf.Sqrt(3f);                  // rayon de l'hexagone
        float lineHalf = r * 0.03f;
        Color line = new Color(0.06f, 0.07f, 0.09f, 0.6f);
        Color cell = new Color(0.10f, 0.12f, 0.16f, 0.03f);

        // Centres des alvéoles dans la tuile (+ voisins pour le raccord)
        var centers = new System.Collections.Generic.List<Vector2>();
        for (int iy = -1; iy <= 3; iy++)
        {
            float y = iy * 1.5f * r;
            float shift = (iy & 1) == 1 ? w * 0.5f : 0f;
            for (int ix = -1; ix <= 2; ix++) centers.Add(new Vector2(ix * w + shift, y));
        }

        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                Vector2 c1 = Vector2.zero, c2 = Vector2.zero;
                float d1 = float.MaxValue, d2 = float.MaxValue;
                foreach (Vector2 c in centers)
                {
                    float d = (p - c).sqrMagnitude;
                    if (d < d1) { d2 = d1; c2 = c1; d1 = d; c1 = c; }
                    else if (d < d2) { d2 = d; c2 = c; }
                }
                // distance à la frontière de Voronoï entre les deux centres les plus proches
                float edge = (d2 - d1) / (2f * (c2 - c1).magnitude);
                float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(lineHalf + 1.2f, lineHalf - 0.3f, edge));
                px[y * w + x] = Color.Lerp(cell, line, t);
            }
        tex.SetPixels(px);
        tex.Apply();
        File.WriteAllBytes(TexturePath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(TexturePath, ImportAssetOptions.ForceUpdate);
        var importer = (TextureImporter)AssetImporter.GetAtPath(TexturePath);
        importer.textureType = TextureImporterType.Default;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.mipmapEnabled = true;
        importer.anisoLevel = 4;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
    }

    static Material CreateTransparentMaterial(string name, Texture2D tex)
    {
        string path = Folder + "/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Smoothness", 0.1f);
        m.SetFloat("_Metallic", 0f);

        // Surface transparente (alpha blend), visible des deux côtés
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

    static Material CreateAntiReflectGlass(Material src)
    {
        string path = Folder + "/" + src.name + "_MothEye.mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) AssetDatabase.DeleteAsset(path);
        Material m = new Material(src) { name = src.name + "_MothEye" };
        // Verre "anti-reflet" : quasi mat, teinte gris-bleu sombre
        m.SetColor("_BaseColor", new Color(0.36f, 0.42f, 0.50f));
        m.SetFloat("_Smoothness", 0.05f);
        m.SetFloat("_Metallic", 0f);
        m.SetFloat("_SpecularHighlights", 0f);
        m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        m.SetFloat("_EnvironmentReflections", 0f);
        m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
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
