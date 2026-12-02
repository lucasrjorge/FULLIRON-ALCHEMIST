using UnityEngine;

namespace Fulliron.Alchemy
{
    public class GolemSpawner : MonoBehaviour
    {
        [SerializeField] GolemController template;
        [SerializeField] Transform spawnPoint;
        [SerializeField, Min(0f)] float defaultLifetime = 30f;

        GolemController current;

        public GolemController Current => current;

        public void ResetSpawner()
        {
            if (current != null)
                current.Defeat();
            current = null;
        }

        public GolemController Spawn(float duration = 0f)
        {
            if (template == null)
            {
                PrototypeLog.Log("GolemSpawner: template não configurado.");
                return null;
            }

            if (current != null)
                current.Defeat();

            Vector3 position = spawnPoint != null ? spawnPoint.position : transform.position;
            current = Instantiate(template, position, Quaternion.identity);
            current.gameObject.SetActive(true);
            current.Begin(duration > 0f ? duration : defaultLifetime);
            PrototypeLog.Log("Golem invocado.");
            return current;
        }
    }
}
