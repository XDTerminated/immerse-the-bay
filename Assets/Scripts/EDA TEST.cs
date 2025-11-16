using System.Collections;
using System.Collections.Generic;
using UnityEngine;
// must include this to access the streams
using OpenBCI.Network.Streams;

public class EDA_TEST : MonoBehaviour
{
    //must include this to access the streams
    //can grab any of the data streams you want
    // (e.g. ExGStream, EMGJoystickStream, AverageBandPowerStream, FFTStream, etc.)
    [SerializeField] private GaleaAuxStream Stream;
    public GameObject Cube;

    // Start is called before the first frame update
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {
        // Check if Stream exists before accessing
        if (Stream != null)
        {
            // Get EDA data buffer
            var edaBuffer = Stream.GetEDAData();

            // Check if buffer has data
            if (edaBuffer != null && edaBuffer.Length > 0)
            {
                // Get the latest EDA value (last element in buffer)
                float edaValue = edaBuffer[^1];
                //Debug.Log(edaValue);

                if (edaValue > 3)
                {
                    transform.position = new Vector3(transform.position.x, transform.position.y, transform.position.z + 0.1f);
                    Debug.Log("backwards");
                }
                else
                {
                    transform.position = new Vector3(transform.position.x, transform.position.y, transform.position.z - 0.1f);
                    Debug.Log("forwards");
                }
            }
            else
            {
                Debug.Log("EDA buffer is null or empty");
            }
        }
        else
        {
            Debug.Log("Stream is null");
        }
    }
}