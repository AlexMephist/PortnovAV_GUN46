using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class PlayerMove : MonoBehaviour
{
    [SerializeField] private Transform _player;
    
    private Tilemap _map;
    private Camera _camera;
 
    // Start is called before the first frame update
    void Start()
    {
        _map = GetComponent<Tilemap>();
        _camera = Camera.main;
    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            Vector3 clickWorldPosition = _camera.ScreenToWorldPoint(Input.mousePosition);
            Vector3Int clickCelldPosition = _map.WorldToCell(clickWorldPosition);

            _player.transform.position = clickCelldPosition;
        }
    }
}
