using UnityEngine;

namespace Fulliron.Alchemy
{
    public class GrimoireTouchReveal : MonoBehaviour
    {
        [SerializeField] GrimoireBook book;
        [SerializeField] string hint;
        [SerializeField, Min(0.005f)] float touchRadius = 0.05f;

        bool showing;

        public void Configure(GrimoireBook owner, string revealHint)
        {
            book = owner;
            hint = revealHint;
        }

        void Update()
        {
            if (book == null)
                return;

            bool near = book.IsHandNear(transform.position, touchRadius);
            if (near && !showing)
            {
                showing = true;
                book.ShowHint(this, hint, transform.position);
            }
            else if (!near && showing)
            {
                showing = false;
                book.HideHint(this);
            }
        }

        void OnDisable()
        {
            if (!showing)
                return;

            showing = false;
            if (book != null)
                book.HideHint(this);
        }
    }
}
