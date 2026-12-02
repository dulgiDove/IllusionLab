using UnityEngine;

namespace IllusionGame.Map
{
    public sealed class ShepardTablesExperiment : MonoBehaviour
    {
        [SerializeField] private Transform leftTabletop;
        [SerializeField] private Transform rightTabletop;
        [SerializeField] private GameObject leftLegs;
        [SerializeField] private GameObject rightLegs;
        [SerializeField] private GameObject leftApron;
        [SerializeField] private GameObject rightApron;
        private MapTransitionNetworkState maps;
        private StagePresentationController presentation;
        private Vector3 leftStartLocalPosition;
        private Quaternion leftStartLocalRotation;
        private bool initialized;

        private void Awake()
        {
            if (leftTabletop == null) leftTabletop = transform.Find("Left Table/Tabletop");
            if (rightTabletop == null) rightTabletop = transform.Find("Right Table/Tabletop");
            if (leftLegs == null) leftLegs = transform.Find("Left Table/Legs")?.gameObject;
            if (rightLegs == null) rightLegs = transform.Find("Right Table/Legs")?.gameObject;
            if (leftApron == null) leftApron = transform.Find("Left Table/Front Apron")?.gameObject;
            if (rightApron == null) rightApron = transform.Find("Right Table/Front Apron")?.gameObject;
            if (leftTabletop == null || rightTabletop == null) return;
            var shared = CreateTabletopMesh();
            leftTabletop.GetComponent<MeshFilter>().sharedMesh = shared;
            rightTabletop.GetComponent<MeshFilter>().sharedMesh = shared;
            leftTabletop.gameObject.SetActive(true);
            rightTabletop.gameObject.SetActive(true);
            leftTabletop.GetComponent<MeshRenderer>().enabled = true;
            rightTabletop.GetComponent<MeshRenderer>().enabled = true;
            leftStartLocalPosition = leftTabletop.localPosition;
            leftStartLocalRotation = leftTabletop.localRotation;
            initialized = true;
        }

        private void Start()
        {
            maps = FindFirstObjectByType<MapTransitionNetworkState>();
            presentation = FindFirstObjectByType<StagePresentationController>();
        }

        private void Update()
        {
            if (!initialized || maps == null) return;
            var state = maps.CurrentStageState.Value;
            var reveal = presentation != null
                ? presentation.ShouldShowRevealVisuals(state)
                : state == StageState.Reveal || state == StageState.Completed;
            if (leftLegs != null) leftLegs.SetActive(!reveal);
            if (rightLegs != null) rightLegs.SetActive(!reveal);
            if (leftApron != null) leftApron.SetActive(!reveal);
            if (rightApron != null) rightApron.SetActive(!reveal);
            if (!reveal)
            {
                leftTabletop.localPosition = leftStartLocalPosition;
                leftTabletop.localRotation = leftStartLocalRotation;
                return;
            }
            const float duration = 2.5f;
            var revealElapsed = presentation != null
                ? presentation.RevealVisualElapsedSeconds(state)
                : float.PositiveInfinity;
            var t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(revealElapsed / duration));
            var startPosition = leftTabletop.parent.TransformPoint(leftStartLocalPosition);
            var startRotation = leftTabletop.parent.rotation * leftStartLocalRotation;
            leftTabletop.position = Vector3.Lerp(startPosition, rightTabletop.position, t);
            leftTabletop.rotation = Quaternion.Slerp(startRotation, rightTabletop.rotation, t);
        }

        private static Mesh CreateTabletopMesh()
        {
            const float depth = .05f;
            var mesh = new Mesh { name = "Shared Shepard Tabletop Geometry" };
            mesh.vertices = new[]
            {
                new Vector3(-1.7f,-.52f,-depth), new Vector3(1.7f,-.8f,-depth), new Vector3(1.7f,.52f,-depth), new Vector3(-1.7f,.8f,-depth),
                new Vector3(-1.7f,-.52f, depth), new Vector3(1.7f,-.8f, depth), new Vector3(1.7f,.52f, depth), new Vector3(-1.7f,.8f, depth)
            };
            mesh.triangles = new[]
            {
                0,2,1, 0,3,2, 4,5,6, 4,6,7,
                0,1,5, 0,5,4, 1,2,6, 1,6,5,
                2,3,7, 2,7,6, 3,0,4, 3,4,7
            };
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }
    }
}
