using UnityEngine;
using UnityEngine.InputSystem;

namespace RTS.Client
{
    /// <summary>WASD or arrows pan, mouse wheel zooms. Never touches the simulation.</summary>
    public sealed class RtsCamera : MonoBehaviour
    {
        [SerializeField] float _panSpeed = 1f; // per unit of camera height, per second
        [SerializeField] float _zoomStep = 4f;
        [SerializeField] float _minHeight = 10f;
        [SerializeField] float _maxHeight = 90f;
        [SerializeField] float _panLimit = 70f;

        void Update()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;

            if (keyboard != null)
            {
                var pan = Vector3.zero;
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) pan.z += 1;
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) pan.z -= 1;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) pan.x += 1;
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) pan.x -= 1;
                transform.position += pan.normalized * (_panSpeed * transform.position.y * Time.unscaledDeltaTime);
                var clamped = transform.position;
                clamped.x = Mathf.Clamp(clamped.x, -_panLimit, _panLimit);
                clamped.z = Mathf.Clamp(clamped.z, -_panLimit - clamped.y, _panLimit);
                transform.position = clamped;
            }

            var scroll = mouse?.scroll.ReadValue().y ?? 0f;
            if (scroll == 0f) return;
            var next = transform.position + transform.forward * (Mathf.Sign(scroll) * _zoomStep);
            if (next.y >= _minHeight && next.y <= _maxHeight)
                transform.position = next;
        }
    }
}
