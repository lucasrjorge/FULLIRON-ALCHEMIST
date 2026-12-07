using UnityEngine;

namespace Fulliron.Alchemy
{
    [RequireComponent(typeof(SimpleButton))]
    public class WaterDispenser : MonoBehaviour
    {
        [SerializeField] WaterBucket bucket;
        [SerializeField] Transform spout;
        [SerializeField, Min(0f)] float fillRadius = 0.75f;

        SimpleButton button;

        void Awake()
        {
            button = GetComponent<SimpleButton>();
            if (bucket == null)
                bucket = GetComponentInParent<WaterBucket>();
        }

        void OnEnable()
        {
            if (button == null)
                button = GetComponent<SimpleButton>();
            if (button != null)
                button.OnPressed.AddListener(Fill);
        }

        void OnDisable()
        {
            if (button != null)
                button.OnPressed.RemoveListener(Fill);
        }

        public void Fill()
        {
            if (bucket == null)
                bucket = Object.FindAnyObjectByType<WaterBucket>();

            if (bucket == null)
            {
                PrototypeLog.Log("Torneira: balde funcional não encontrado.");
                return;
            }

            var point = spout != null ? spout.position : transform.position;
            if (Vector3.Distance(bucket.transform.position, point) > fillRadius)
            {
                PrototypeLog.Log("Torneira: coloque o balde sob o bico antes de abrir.");
                return;
            }

            bucket.Fill();
        }
    }
}
