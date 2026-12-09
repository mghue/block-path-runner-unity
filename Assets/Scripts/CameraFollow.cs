using UnityEngine;

namespace BlockPathRunner
{
    public class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public Vector3 offset = new Vector3(4.5f, 1.6f, -10f);
        public float followSpeed = 4f;

        private void LateUpdate()
        {
            if (target == null)
            {
                return;
            }

            Vector3 desired = target.position + offset;
            transform.position = Vector3.Lerp(transform.position, desired, Time.deltaTime * followSpeed);
        }
    }
}
