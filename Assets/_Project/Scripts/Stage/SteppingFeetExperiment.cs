using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEngine;

namespace IllusionGame.Map
{
    public sealed class SteppingFeetExperiment : MonoBehaviour
    {
        [Header("Radial stimulus")]
        [SerializeField, Min(1f)] private float circleRadius = 4.8f;
        [SerializeField, Min(2)] private int sectorCount = 80;
        [SerializeField, Range(.05f, .9f)] private float centerHoleRadiusRatio = .22f;
        [SerializeField] private GameObject radialGrating;
        [SerializeField] private GameObject neutralBackground;

        [Header("Synchronized annular sectors")]
        [SerializeField] private Transform yellowFoot;
        [SerializeField] private Transform blueFoot;
        [SerializeField, Range(.1f, .95f)] private float yellowRadiusRatio = .76f;
        [SerializeField, Range(.1f, .99f)] private float blueRadiusRatio = .92f;
        [SerializeField, Range(.01f, .5f)] private float radialThicknessRatio = .08f;
        [SerializeField, Range(1f, 90f)] private float angularWidthDegrees = 9f;
        [SerializeField, Range(1, 64)] private int arcSubdivisions = 12;
        [SerializeField, Min(.1f)] private float angularSpeedDegreesPerSecond = 9f;

        [Header("Reveal")]
        [SerializeField] private GameObject synchronizationGuide;
        [SerializeField] private TMP_Text speedInformation;

        private MapTransitionNetworkState maps;
        private StagePresentationController presentation;
        private Mesh runtimeGratingMesh;
        private Mesh runtimeYellowMesh;
        private Mesh runtimeBlueMesh;

        public float AngularSpeedDegreesPerSecond => angularSpeedDegreesPerSecond;
        public int SectorCount => sectorCount;
        public int BlackSectorCount => sectorCount / 2;
        public int WhiteSectorCount => sectorCount / 2;
        public float CircleRadius => circleRadius;
        public float CenterHoleRadiusRatio => centerHoleRadiusRatio;
        public float YellowInnerRadius => circleRadius * (yellowRadiusRatio - radialThicknessRatio * .5f);
        public float YellowOuterRadius => circleRadius * (yellowRadiusRatio + radialThicknessRatio * .5f);
        public float BlueInnerRadius => circleRadius * (blueRadiusRatio - radialThicknessRatio * .5f);
        public float BlueOuterRadius => circleRadius * (blueRadiusRatio + radialThicknessRatio * .5f);

        private void Awake()
        {
            BuildStimulusGeometry();
        }

        private void Start()
        {
            maps = FindFirstObjectByType<MapTransitionNetworkState>();
            presentation = FindFirstObjectByType<StagePresentationController>();
        }

        private void Update()
        {
            var state = maps == null ? StageState.Entering : maps.CurrentStageState.Value;
            var moving = state == StageState.Question || state == StageState.Reveal || state == StageState.Completed;
            var reveal = presentation != null
                ? presentation.ShouldShowRevealVisuals(state)
                : state == StageState.Reveal || state == StageState.Completed;
            if (radialGrating != null) radialGrating.SetActive(!reveal);
            if (neutralBackground != null) neutralBackground.SetActive(reveal);
            if (synchronizationGuide != null) synchronizationGuide.SetActive(reveal);
            if (speedInformation != null)
            {
                speedInformation.gameObject.SetActive(reveal);
                speedInformation.text = $"Same shared angular phase  \u00B7  {angularSpeedDegreesPerSecond:0.#}\u00B0/s";
            }

            double synchronizedTime = NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening
                ? NetworkManager.Singleton.ServerTime.Time
                : Time.timeAsDouble;
            float sharedAngle = moving
                ? Mathf.Repeat((float)(synchronizedTime * angularSpeedDegreesPerSecond), 360f)
                : 0f;
            ApplySharedPhase(sharedAngle);
        }

        private void BuildStimulusGeometry()
        {
            sectorCount = Mathf.Max(2, sectorCount);
            if ((sectorCount & 1) != 0) sectorCount++;
            arcSubdivisions = Mathf.Max(1, arcSubdivisions);

            if (radialGrating != null && radialGrating.TryGetComponent(out MeshFilter gratingFilter))
            {
                runtimeGratingMesh = CreateRadialGratingMesh(
                    circleRadius * centerHoleRadiusRatio,
                    circleRadius,
                    sectorCount);
                gratingFilter.sharedMesh = runtimeGratingMesh;
            }

            runtimeYellowMesh = AssignAnnularSectorMesh(
                yellowFoot,
                YellowInnerRadius,
                YellowOuterRadius,
                "Yellow Annular Sector");
            runtimeBlueMesh = AssignAnnularSectorMesh(
                blueFoot,
                BlueInnerRadius,
                BlueOuterRadius,
                "Blue Annular Sector");
        }

        private Mesh AssignAnnularSectorMesh(Transform target, float innerRadius, float outerRadius, string meshName)
        {
            if (target == null || !target.TryGetComponent(out MeshFilter filter)) return null;

            var mesh = CreateAnnularSectorMesh(
                Mathf.Max(0f, innerRadius),
                Mathf.Max(innerRadius, outerRadius),
                angularWidthDegrees,
                arcSubdivisions,
                meshName);
            filter.sharedMesh = mesh;
            target.localPosition = new Vector3(0f, 0f, .18f);
            target.localRotation = Quaternion.identity;
            target.localScale = Vector3.one;
            return mesh;
        }

        private void ApplySharedPhase(float sharedAngleDegrees)
        {
            Quaternion sharedRotation = Quaternion.Euler(0f, 0f, sharedAngleDegrees);
            if (yellowFoot != null) yellowFoot.localRotation = sharedRotation;
            if (blueFoot != null) blueFoot.localRotation = sharedRotation;

            if (synchronizationGuide != null)
            {
                float length = BlueOuterRadius;
                float radians = sharedAngleDegrees * Mathf.Deg2Rad;
                var radial = new Vector3(Mathf.Cos(radians), Mathf.Sin(radians), 0f);
                synchronizationGuide.transform.localPosition = radial * length * .5f + Vector3.forward * .03f;
                synchronizationGuide.transform.localRotation = sharedRotation;
                synchronizationGuide.transform.localScale = new Vector3(length, .045f, .035f);
            }
        }

        private static Mesh CreateRadialGratingMesh(float innerRadius, float outerRadius, int totalSectors)
        {
            var vertices = new Vector3[totalSectors * 4];
            var uv = new Vector2[vertices.Length];
            var blackTriangles = new List<int>(totalSectors * 3);
            var whiteTriangles = new List<int>(totalSectors * 3);
            float step = 360f / totalSectors;

            for (int sector = 0; sector < totalSectors; sector++)
            {
                float start = sector * step * Mathf.Deg2Rad;
                float end = (sector + 1) * step * Mathf.Deg2Rad;
                int vertex = sector * 4;
                vertices[vertex] = Polar(innerRadius, start);
                vertices[vertex + 1] = Polar(outerRadius, start);
                vertices[vertex + 2] = Polar(outerRadius, end);
                vertices[vertex + 3] = Polar(innerRadius, end);
                uv[vertex] = new Vector2(0f, 0f);
                uv[vertex + 1] = new Vector2(1f, 0f);
                uv[vertex + 2] = new Vector2(1f, 1f);
                uv[vertex + 3] = new Vector2(0f, 1f);

                List<int> triangles = (sector & 1) == 0 ? blackTriangles : whiteTriangles;
                triangles.Add(vertex);
                triangles.Add(vertex + 1);
                triangles.Add(vertex + 2);
                triangles.Add(vertex);
                triangles.Add(vertex + 2);
                triangles.Add(vertex + 3);
            }

            var mesh = new Mesh { name = "Runtime 80 Sector Radial Grating" };
            mesh.hideFlags = HideFlags.DontSave;
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.subMeshCount = 2;
            mesh.SetTriangles(blackTriangles, 0);
            mesh.SetTriangles(whiteTriangles, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh CreateAnnularSectorMesh(
            float innerRadius,
            float outerRadius,
            float widthDegrees,
            int subdivisions,
            string meshName)
        {
            int columnCount = subdivisions + 1;
            var vertices = new Vector3[columnCount * 2];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[subdivisions * 6];
            float halfWidth = widthDegrees * .5f;

            for (int column = 0; column < columnCount; column++)
            {
                float t = column / (float)subdivisions;
                float angle = Mathf.Lerp(-halfWidth, halfWidth, t) * Mathf.Deg2Rad;
                int vertex = column * 2;
                vertices[vertex] = Polar(innerRadius, angle);
                vertices[vertex + 1] = Polar(outerRadius, angle);
                uv[vertex] = new Vector2(t, 0f);
                uv[vertex + 1] = new Vector2(t, 1f);
            }

            for (int segment = 0; segment < subdivisions; segment++)
            {
                int vertex = segment * 2;
                int triangle = segment * 6;
                triangles[triangle] = vertex;
                triangles[triangle + 1] = vertex + 1;
                triangles[triangle + 2] = vertex + 3;
                triangles[triangle + 3] = vertex;
                triangles[triangle + 4] = vertex + 3;
                triangles[triangle + 5] = vertex + 2;
            }

            var mesh = new Mesh { name = meshName };
            mesh.hideFlags = HideFlags.DontSave;
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Vector3 Polar(float radius, float radians)
        {
            return new Vector3(Mathf.Cos(radians) * radius, Mathf.Sin(radians) * radius, 0f);
        }

        private void OnDestroy()
        {
            DestroyRuntimeMesh(runtimeGratingMesh);
            DestroyRuntimeMesh(runtimeYellowMesh);
            DestroyRuntimeMesh(runtimeBlueMesh);
        }

        private static void DestroyRuntimeMesh(Mesh mesh)
        {
            if (mesh == null) return;
            if (Application.isPlaying) Destroy(mesh);
            else DestroyImmediate(mesh);
        }
    }
}
