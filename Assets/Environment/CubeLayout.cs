using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CubeLayout : MonoBehaviour
{

    public GameObject cubePrefab;

    public float count;

    public float RadialMin;
    public float RadialMax;
    
    
    // Start is called before the first frame update
    void Start()
    {
        for (int i = 0; i < count; i++)
        {
            var cube = Instantiate(cubePrefab);
            Vector3 pos = Random.insideUnitCircle.normalized;
            pos.z = pos.y;
            pos.y = 0;
            pos = pos.normalized * Random.Range(RadialMin, RadialMax);
            float scale = Random.Range(10, 20);
            pos.y = Random.Range(0, scale / 2f);
            cube.transform.position = pos;
            cube.transform.localScale = Vector3.one * scale;
            cube.transform.rotation = Random.rotation;
        }    
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
