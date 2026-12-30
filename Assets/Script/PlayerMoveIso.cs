using UnityEngine;
using UnityEngine.Tilemaps;

public class PlayerMoveIso : MonoBehaviour
{
    [SerializeField] private Transform _player;
    [SerializeField] private Tilemap _map;

    private Camera _camera;

    void Start()
    {
        if (_map == null) _map = GetComponent<Tilemap>();
        _camera = Camera.main;
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            Vector3 mousePos = Input.mousePosition;
            mousePos.z = -_camera.transform.position.z;
            Vector3 clickWorldPosition = _camera.ScreenToWorldPoint(mousePos);

            Vector3Int cell = _map.WorldToCell(clickWorldPosition);
            Vector3 target = _map.CellToWorld(cell) + _map.tileAnchor;

            target.z = 0f;
            _player.transform.position = target;
        }
    }
}
