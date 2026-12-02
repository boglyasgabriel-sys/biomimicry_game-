using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

/// <summary>
/// Outil éditeur : prépare la solution du quiz TrainNoise dans City_Winter.
/// Menu : Biomimicry > Setup Kingfisher Train (City_Winter)
///  - crée un mesh de locomotive (train-engine du Toon City Pack) dont le bout du nez est étiré
///    et affiné comme le bec du martin-pêcheur (moins de bruit en sortie de tunnel)
///  - crée "replace_train" (désactivé) à côté du wagon de tête, avec un WagonFollower
///  - ajoute un TrainReplacer (oldTrain = wagon de tête, newTrain = replace_train) et le relie au QuizManager
/// Relançable sans risque.
/// </summary>
public static class TrainSetupTool
{
    const string ScenePath = "Assets/Scenes/City_Winter.unity";
    const string FbxPath = "Assets/Loading Games/Toon City Pack/Models/Vehicles/train.fbx";
    const string Folder = "Assets/materials/Train";
    const string MeshPath = Folder + "/train-engine-kingfisher.asset";
    const string LeadWagonPath = "modifJeys/QuizzBat/train/ObjTrain/wagon1";

    // Étirement du nez : la partie avant (au-delà de NoseStart du bout) est allongée et affinée
    const float NoseStartFromTip = 3.2f; // m depuis l'avant
    const float Stretch = 1.9f;          // facteur d'allongement de cette partie
    const float TaperWidth = 0.45f;      // réduction de largeur au bout (0..1)
    const float TaperHeight = 0.35f;     // réduction de hauteur au bout (0..1)

    [MenuItem("Biomimicry/Setup Kingfisher Train (City_Winter)")]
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
        if (EditorApplication.isPlaying) return "Train setup : quitte le Play mode avant de lancer l'outil.";
        var scene = EditorSceneManager.GetActiveScene();

        GameObject lead = GameObject.Find(LeadWagonPath);
        if (lead == null) return "Train setup : wagon de tête " + LeadWagonPath + " introuvable.";
        WagonFollower leadFollower = lead.GetComponent<WagonFollower>();

        Mesh nose = BuildKingfisherMesh(out string meshInfo);
        if (nose == null) return "Train setup : " + meshInfo;

        Material mat = lead.GetComponent<Renderer>().sharedMaterial;

        // --- replace_train ------------------------------------------------------------
        Transform parent = lead.transform.parent;
        Transform old = parent.Find("replace_train");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        GameObject newTrain = new GameObject("replace_train");
        Undo.RegisterCreatedObjectUndo(newTrain, "replace_train");
        newTrain.transform.SetParent(parent, false);
        newTrain.transform.SetPositionAndRotation(lead.transform.position, lead.transform.rotation);

        // Le WagonFollower tourne l'objet de -90° en X (wagons importés "Z en haut") :
        // la locomotive (Y en haut) est donc placée dans un enfant tourné de +90° en X.
        GameObject body = new GameObject("kingfisher_engine", typeof(MeshFilter), typeof(MeshRenderer));
        body.transform.SetParent(newTrain.transform, false);
        body.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        body.GetComponent<MeshFilter>().sharedMesh = nose;
        body.GetComponent<MeshRenderer>().sharedMaterial = mat;

        WagonFollower follower = newTrain.AddComponent<WagonFollower>();
        if (leadFollower != null)
        {
            follower.waypoints = leadFollower.waypoints;
            follower.speed = leadFollower.speed;
            follower.rotationSpeed = leadFollower.rotationSpeed;
            follower.startDelay = 0f;
        }
        newTrain.SetActive(false);

        // --- TrainReplacer + QuizManager ------------------------------------------------
        GameObject host = GameObject.Find("QuizzBat/TrainNoise") ?? parent.gameObject;
        TrainReplacer replacer = host.GetComponent<TrainReplacer>();
        if (replacer == null) replacer = Undo.AddComponent<TrainReplacer>(host);
        replacer.oldTrain = lead;
        replacer.newTrain = newTrain;
        replacer.isReplaced = false;
        EditorUtility.SetDirty(replacer);

        QuizManager qm = Object.FindAnyObjectByType<QuizManager>(FindObjectsInactive.Include);
        if (qm != null) { qm.trainReplacer = replacer; EditorUtility.SetDirty(qm); }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "Train setup OK : " + meshInfo + ", TrainReplacer sur " + host.name + (qm == null ? "\n  ! QuizManager introuvable" : "");
    }

    /// <summary>Copie lisible du mesh train-engine avec le bout du nez allongé et affiné.</summary>
    static Mesh BuildKingfisherMesh(out string info)
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(FbxPath);
        bool wasReadable = importer.isReadable;
        if (!wasReadable) { importer.isReadable = true; importer.SaveAndReimport(); }

        Mesh src = null;
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(FbxPath))
            if (o is Mesh m && m.name.StartsWith("train-engine")) { src = m; break; }
        if (src == null)
        {
            info = "mesh train-engine introuvable dans " + FbxPath;
            return null;
        }

        Mesh mesh = Object.Instantiate(src);
        mesh.name = "train-engine-kingfisher";

        // restaure le réglage d'import d'origine (la copie garde ses propres données)
        if (!wasReadable) { importer.isReadable = false; importer.SaveAndReimport(); }

        Vector3[] v = mesh.vertices;
        mesh.RecalculateBounds();
        Bounds b = mesh.bounds; // (src peut avoir été rechargé par le réimport)
        float originalLength = b.size.z;
        float tip = b.max.z;
        float start = tip - NoseStartFromTip;
        // centre du nez (axe vers lequel on affine) : moyenne des sommets de la zone avant
        Vector2 axis = Vector2.zero; int n = 0;
        foreach (var p in v) if (p.z > start) { axis += new Vector2(p.x, p.y); n++; }
        axis = n > 0 ? axis / n : new Vector2(b.center.x, b.center.y);

        for (int i = 0; i < v.Length; i++)
        {
            if (v[i].z <= start) continue;
            float t = (v[i].z - start) / (tip - start); // 0 au début du nez, 1 au bout
            float ease = t * t;                          // affinement progressif, plus fort vers la pointe
            v[i].z = start + (v[i].z - start) * Stretch;
            v[i].x = axis.x + (v[i].x - axis.x) * (1f - TaperWidth * ease);
            v[i].y = axis.y + (v[i].y - axis.y) * (1f - TaperHeight * ease);
        }
        mesh.vertices = v;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        mesh.RecalculateTangents();

        EnsureFolder(Folder);
        if (AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath) != null) AssetDatabase.DeleteAsset(MeshPath);
        AssetDatabase.CreateAsset(mesh, MeshPath);
        info = "nez +" + (NoseStartFromTip * (Stretch - 1f)).ToString("F1") + " m (longueur " + originalLength.ToString("F1") + " -> " + mesh.bounds.size.z.ToString("F1") + " m)";
        return mesh;
    }

    static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
    }
}
