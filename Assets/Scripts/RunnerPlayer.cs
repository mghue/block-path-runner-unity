using System.Collections.Generic;
using UnityEngine;

namespace BlockPathRunner
{
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(BoxCollider2D))]
    public class RunnerPlayer : MonoBehaviour
    {
        public float baseRunSpeed = 4.6f;
        public float fallResetY = -7f;
        public float manualMoveSpeed = 3.2f;
        public float manualJumpForce = 10.5f;

        private readonly HashSet<PlacedBlock> _recentBlocks = new HashSet<PlacedBlock>();
        private Rigidbody2D _body;
        private BoxCollider2D _collider;
        private SpriteRenderer _renderer;
        private Transform _eyeVisual;
        private float _boostTimer;
        private float _boostSpeed;
        private bool _running;
        private bool _grounded;
        private Vector3 _startPosition;

        public bool IsRunning
        {
            get { return _running; }
        }

        public bool FellOut
        {
            get { return transform.position.y < fallResetY; }
        }

        public void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _collider = GetComponent<BoxCollider2D>();
            _renderer = gameObject.AddComponent<SpriteRenderer>();
            _renderer.sprite = SpriteFactory.Pixel;
            _renderer.color = new Color(0.16f, 0.18f, 0.20f);
            _renderer.sortingOrder = 8;

            CreateEye();

            _collider.size = new Vector2(0.55f, 0.9f);
            _body.freezeRotation = true;
            _body.gravityScale = 3.2f;
            _body.interpolation = RigidbodyInterpolation2D.Interpolate;
            _startPosition = transform.position;
        }

        private void Update()
        {
            float bob = Mathf.Sin(Time.time * (_running ? 18f : 5f)) * (_running ? 0.05f : 0.035f);
            _renderer.transform.localScale = new Vector3(0.55f + Mathf.Abs(bob), 0.9f - bob, 1f);

            if (_eyeVisual != null)
            {
                float lookAhead = _running ? 0.08f : Mathf.Sin(Time.time * 2.4f) * 0.035f;
                _eyeVisual.localPosition = new Vector3(0.15f + lookAhead, 0.18f, -0.02f);
            }
        }

        public void BeginRun()
        {
            _running = true;
            _recentBlocks.Clear();
        }

        public void StopRun()
        {
            _running = false;
            _body.linearVelocity = Vector2.zero;
            _body.angularVelocity = 0f;
            _boostTimer = 0f;
            _grounded = false;
        }

        public void ResetTo(Vector3 position)
        {
            StopRun();
            transform.position = position;
            transform.localScale = Vector3.one;
            _body.gravityScale = 3.2f;
            _startPosition = position;
        }

        public void ResetToStageStart()
        {
            ResetTo(_startPosition);
        }

        public void FixedUpdate()
        {
            if (!_running)
            {
                _body.linearVelocity = new Vector2(0f, _body.linearVelocity.y);
                return;
            }

            if (_boostTimer > 0f)
            {
                _boostTimer -= Time.fixedDeltaTime;
            }
            else
            {
                _boostSpeed = 0f;
            }

            float horizontalInput = Input.GetAxisRaw("Horizontal");
            float speed = baseRunSpeed + _boostSpeed + horizontalInput * manualMoveSpeed;
            _body.linearVelocity = new Vector2(speed, _body.linearVelocity.y);

            if (_grounded && (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.Space)))
            {
                _body.linearVelocity = new Vector2(_body.linearVelocity.x, manualJumpForce);
                _grounded = false;
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            UpdateGrounded(collision);
            HandleBlockTouch(collision.collider);
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            UpdateGrounded(collision);
            HandleBlockTouch(collision.collider);
        }

        private void OnCollisionExit2D(Collision2D collision)
        {
            _grounded = false;
        }

        private void HandleBlockTouch(Collider2D other)
        {
            var block = other.GetComponent<PlacedBlock>();
            if (block == null || block.Effects == BlockEffect.None || _recentBlocks.Contains(block))
            {
                return;
            }

            _recentBlocks.Add(block);
            ApplyBlockEffects(block);
        }

        private void ApplyBlockEffects(PlacedBlock block)
        {
            ComboProfile profile = block.GetComboProfile();

            if (block.Effects.HasFlag(BlockEffect.Grow) || block.Effects.HasFlag(BlockEffect.Shrink))
            {
                transform.localScale = Vector3.one * profile.TargetScale;
                _body.gravityScale = profile.GravityScale;
            }

            if (block.Effects.HasFlag(BlockEffect.Speed))
            {
                _boostSpeed = Mathf.Max(_boostSpeed, profile.SpeedBoost);
                _boostTimer = Mathf.Max(_boostTimer, profile.BoostDuration);
            }

            if (block.Effects.HasFlag(BlockEffect.Jump))
            {
                _body.linearVelocity = new Vector2(_body.linearVelocity.x, profile.JumpForce);
            }
        }

        private void CreateEye()
        {
            var eye = new GameObject("Eye");
            eye.transform.SetParent(transform, false);
            eye.transform.localPosition = new Vector3(0.15f, 0.18f, -0.02f);
            eye.transform.localScale = new Vector3(0.12f, 0.12f, 1f);

            var eyeRenderer = eye.AddComponent<SpriteRenderer>();
            eyeRenderer.sprite = SpriteFactory.Pixel;
            eyeRenderer.color = Color.white;
            eyeRenderer.sortingOrder = 9;
            _eyeVisual = eye.transform;
        }

        private void UpdateGrounded(Collision2D collision)
        {
            for (int i = 0; i < collision.contactCount; i++)
            {
                if (collision.GetContact(i).normal.y > 0.45f)
                {
                    _grounded = true;
                    return;
                }
            }
        }
    }
}
