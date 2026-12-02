using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;

/// <summary>
/// Outil éditeur : prépare le quiz TrafficJams dans City_Winter (même modèle que flooding).
/// Menu : Biomimicry > Setup Traffic Jam (City_Winter)
///  - QuizzBat/traffic/withTraffic (actif) : 14 voitures pare-chocs contre pare-chocs, de travers,
///    avec fumée d'échappement, sur l'avenue sous le trigger TrafficJams
///  - QuizzBat/traffic/withoutTraffic (désactivé) : 3 voitures espacées et bien alignées
///  - TrafficReplacer sur QuizzBat/traffic, relié au QuizManager
/// Relançable sans risque : les anciens conteneurs sont remplacés.
/// </summary>
public static class TrafficSetupTool
{
    const string ScenePath = "Assets/Scenes/City_Winter.unity";
    const string CarFolder = "Assets/Loading Games/Toon City Pack/Prefabs/Vehicles/Civil Vehicles/";
    static readonly string[] CarNames = { "civil-car-A", "civil-car-B", "civil-car-C", "civil-car-D" };

    // Avenue principale (pièces de route orientées selon X) sous le trigger
    const float RoadZ = 108.33f;   // axe de la route
    const float LaneOffset = 2.0f; // distance axe -> centre de voie
    const float JamStartX = 13.5f; // après le carrefour en T
    const float JamEndX = 47f;     // avant le virage
    const float CarY = 0.2f;

    [MenuItem("Biomimicry/Setup Traffic Jam (City_Winter)")]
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
        if (EditorApplication.isPlaying) return "Traffic setup : quitte le Play mode avant de lancer l'outil.";
        var scene = EditorSceneManager.GetActiveScene();

        GameObject traffic = GameObject.Find("QuizzBat/traffic");
        if (traffic == null) return "Traffic setup : QuizzBat/traffic introuvable.";

        var cars = new List<GameObject>();
        foreach (string n in CarNames)
        {
            GameObject p = AssetDatabase.LoadAssetAtPath<GameObject>(CarFolder + n + ".prefab");
            if (p != null) cars.Add(p);
        }
        if (cars.Count == 0) return "Traffic setup : aucun prefab de voiture trouvé dans " + CarFolder;

        foreach (string n in new[] { "withTraffic", "withoutTraffic" })
        {
            Transform old = traffic.transform.Find(n);
            if (old != null) Object.DestroyImmediate(old.gameObject);
        }

        Material smokeMat = FindSmokeMaterial();
        var rng = new System.Random(42); // disposition identique à chaque lancement

        // --- withTraffic : embouteillage chaotique -----------------------------------------
        GameObject withTraffic = CreateContainer("withTraffic", traffic.transform);
        int count = 0;
        for (int lane = 0; lane < 2; lane++)
        {
            float z = RoadZ + (lane == 0 ? -LaneOffset : LaneOffset);
            float heading = lane == 0 ? 90f : 270f;
            float x = lane == 0 ? JamStartX : JamEndX;
            float dir = lane == 0 ? 1f : -1f;
            for (int i = 0; i < 7; i++)
            {
                GameObject prefab = cars[rng.Next(cars.Count)];
                float yaw = heading + Range(rng, -14f, 14f);
                if (rng.NextDouble() < 0.2) yaw += Range(rng, -28f, 28f) ; // quelques voitures bien en travers
                Vector3 pos = new Vector3(x, CarY, z + Range(rng, -0.6f, 0.6f));
                GameObject car = PlaceCar(prefab, withTraffic.transform, pos, yaw);
                if (smokeMat != null && i % 2 == 0) AddExhaust(car, smokeMat);
                x += dir * Range(4.6f, 5.0f, rng); // pare-chocs contre pare-chocs (voiture ≈ 4,35 m)
                count++;
            }
        }

        // --- withoutTraffic : trafic fluide ----------------------------------------------
        GameObject withoutTraffic = CreateContainer("withoutTraffic", traffic.transform);
        PlaceCar(cars[0 % cars.Count], withoutTraffic.transform, new Vector3(17f, CarY, RoadZ - LaneOffset), 90f);
        PlaceCar(cars[2 % cars.Count], withoutTraffic.transform, new Vector3(36f, CarY, RoadZ - LaneOffset), 90f);
        PlaceCar(cars[1 % cars.Count], withoutTraffic.transform, new Vector3(27f, CarY, RoadZ + LaneOffset), 270f);
        withoutTraffic.SetActive(false);

        // --- TrafficReplacer + QuizManager --------------------------------------------------
        TrafficReplacer replacer = traffic.GetComponent<TrafficReplacer>();
        if (replacer == null) replacer = Undo.AddComponent<TrafficReplacer>(traffic);
        replacer.withTraffic = withTraffic;
        replacer.withoutTraffic = withoutTraffic;
        replacer.isReplaced = false;
        EditorUtility.SetDirty(replacer);

        string qmInfo = "";
        QuizManager qm = Object.FindAnyObjectByType<QuizManager>(FindObjectsInactive.Include);
        if (qm != null) { qm.trafficReplacer = replacer; EditorUtility.SetDirty(qm); }
        else qmInfo = "\n  ! QuizManager introuvable : assigne trafficReplacer à la main.";

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "Traffic setup OK : " + count + " voitures dans withTraffic, 3 dans withoutTraffic, fumée=" +
               (smokeMat != null ? smokeMat.name : "aucune") + qmInfo;
    }

    // ---------------------------------------------------------------------------------

    static GameObject CreateContainer(string name, Transform parent)
    {
        GameObject go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, name);
        go.transform.SetParent(parent, false);
        go.transform.position = Vector3.zero; // les voitures sont placées en coordonnées monde
        return go;
    }

    static GameObject PlaceCar(GameObject prefab, Transform parent, Vector3 pos, float yaw)
    {
        GameObject car = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        car.transform.position = pos;
        car.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        return car;
    }

    /// <summary>Petit panache gris à l'arrière de la voiture.</summary>
    static void AddExhaust(GameObject car, Material mat)
    {
        GameObject fx = new GameObject("ExhaustSmoke");
        fx.transform.SetParent(car.transform, false);
        fx.transform.localPosition = new Vector3(0.5f, 0.35f, -2.25f);
        fx.transform.localRotation = Quaternion.Euler(-60f, 180f, 0f); // vers l'arrière et vers le haut

        ParticleSystem ps = fx.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
        main.startColor = new Color(0.55f, 0.55f, 0.58f, 0.55f);
        main.gravityModifier = -0.05f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 40;

        var emission = ps.emission;
        emission.rateOverTime = 7f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 15f;
        shape.radius = 0.05f;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(new Color(0.6f, 0.6f, 0.62f), 0f), new GradientColorKey(new Color(0.8f, 0.8f, 0.82f), 1f) },
                  new[] { new GradientAlphaKey(0.55f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.8f));

        ParticleSystemRenderer r = fx.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ps.Play();
    }

    /// <summary>Réutilise le matériau de fumée déjà présent dans la scène (cheminées d'usine...).</summary>
    static Material FindSmokeMaterial()
    {
        foreach (ParticleSystemRenderer r in Object.FindObjectsByType<ParticleSystemRenderer>(FindObjectsInactive.Include))
            if (r.sharedMaterial != null && r.sharedMaterial.shader.name.Contains("Particle")) return r.sharedMaterial;
        Material def = AssetDatabase.GetBuiltinExtraResource<Material>("Default-ParticleSystem.mat");
        return def;
    }

    static float Range(System.Random rng, float min, float max) => (float)(min + rng.NextDouble() * (max - min));
    static float Range(float min, float max, System.Random rng) => Range(rng, min, max);
}
