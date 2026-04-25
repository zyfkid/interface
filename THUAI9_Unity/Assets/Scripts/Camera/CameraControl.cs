using THUAI9.Unity.Core;
using THUAI9.Unity.Render;
using UnityEngine;

namespace THUAI9.Unity.CameraControlNS
{
    /// <summary>
    /// 2D 正交相机控制：支持键盘平移、中键拖拽、滚轮缩放，
    /// 并会在首帧地图准备完成后自动适配 THUAI9 当前地图尺寸。
    /// </summary>
    public class CameraControl : MonoBehaviour
    {
        [Header("相机移动速度")]
        public float moveSpeed = 20f;

        [Header("缩放速度")]
        public float zoomSpeed = 5f;

        [Header("最小缩放")]
        public float minZoom = 6f;

        [Header("最大缩放")]
        public float maxZoom = 100f;

        [Header("是否在首帧自动适配地图")]
        public bool autoFitOnFirstFrame = true;

        private Camera _mainCamera;
        private Vector3 _lastMousePosition;
        private bool _hasFittedToMap;

        private void Awake()
        {
            _mainCamera = GetComponent<Camera>();
            if (_mainCamera == null)
            {
                _mainCamera = Camera.main;
            }
        }

        private void OnEnable()
        {
            if (RenderManager.Instance != null)
            {
                RenderManager.Instance.onFirstFrame += HandleFirstFrameReady;
            }
        }

        private void OnDisable()
        {
            if (RenderManager.Instance != null)
            {
                RenderManager.Instance.onFirstFrame -= HandleFirstFrameReady;
            }
        }

        private void Start()
        {
            if (_mainCamera == null)
            {
                _mainCamera = Camera.main;
            }

            if (_mainCamera != null)
            {
                transform.position = Tool.GetWorldCenter(-10f);
                _mainCamera.orthographic = true;
                _mainCamera.orthographicSize = Mathf.Clamp(Tool.GetMapRows() * 0.55f, minZoom, maxZoom);
            }
        }

        private void LateUpdate()
        {
            if (_mainCamera == null)
            {
                return;
            }

            if (autoFitOnFirstFrame && !_hasFittedToMap && CoreParam.map != null)
            {
                FitToMap();
            }

            HandleKeyboardMove();
            HandleMouseDrag();
            HandleZoom();
            ClampPosition();
        }

        private void HandleFirstFrameReady()
        {
            if (autoFitOnFirstFrame)
            {
                FitToMap();
            }
        }

        public void FitToMap()
        {
            if (_mainCamera == null)
            {
                return;
            }

            Rect rect = Tool.GetWorldRect();
            transform.position = new Vector3(rect.center.x, rect.center.y, transform.position.z);

            float verticalSize = rect.height * 0.55f;
            float horizontalSize = rect.width / Mathf.Max(_mainCamera.aspect, 0.01f) * 0.55f;
            _mainCamera.orthographicSize = Mathf.Clamp(Mathf.Max(verticalSize, horizontalSize), minZoom, maxZoom);
            _hasFittedToMap = true;
        }

        private void HandleKeyboardMove()
        {
            float moveX = 0f;
            float moveY = 0f;
            float currentMoveSpeed = moveSpeed * Mathf.Max(_mainCamera.orthographicSize / 20f, 0.5f);

            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow))
            {
                moveY += currentMoveSpeed * Time.unscaledDeltaTime;
            }
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow))
            {
                moveY -= currentMoveSpeed * Time.unscaledDeltaTime;
            }
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow))
            {
                moveX -= currentMoveSpeed * Time.unscaledDeltaTime;
            }
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow))
            {
                moveX += currentMoveSpeed * Time.unscaledDeltaTime;
            }

            transform.position += new Vector3(moveX, moveY, 0f);
        }

        private void HandleMouseDrag()
        {
            if (Input.GetMouseButtonDown(2))
            {
                _lastMousePosition = Input.mousePosition;
            }

            if (Input.GetMouseButton(2))
            {
                Vector3 currentMousePosition = Input.mousePosition;
                Vector3 delta = currentMousePosition - _lastMousePosition;
                float scale = Mathf.Max(_mainCamera.orthographicSize / 20f, 0.3f);
                transform.position -= new Vector3(delta.x, delta.y, 0f) * Time.unscaledDeltaTime * scale;
                _lastMousePosition = currentMousePosition;
            }
        }

        private void HandleZoom()
        {
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) <= Mathf.Epsilon)
            {
                return;
            }

            _mainCamera.orthographicSize -= scroll * zoomSpeed * Mathf.Max(_mainCamera.orthographicSize / 12f, 1f);
            _mainCamera.orthographicSize = Mathf.Clamp(_mainCamera.orthographicSize, minZoom, maxZoom);
        }

        private void ClampPosition()
        {
            Rect rect = Tool.GetWorldRect();
            float halfHeight = _mainCamera.orthographicSize;
            float halfWidth = _mainCamera.orthographicSize * _mainCamera.aspect;

            float minX = rect.xMin + halfWidth;
            float maxX = rect.xMax - halfWidth;
            float minY = rect.yMin + halfHeight;
            float maxY = rect.yMax - halfHeight;

            float clampedX = minX <= maxX ? Mathf.Clamp(transform.position.x, minX, maxX) : rect.center.x;
            float clampedY = minY <= maxY ? Mathf.Clamp(transform.position.y, minY, maxY) : rect.center.y;
            transform.position = new Vector3(clampedX, clampedY, transform.position.z);
        }
    }
}
