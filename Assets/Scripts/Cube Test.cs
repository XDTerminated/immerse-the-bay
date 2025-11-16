using System.Collections;
using System.Collections.Generic;
using UnityEngine;
// must include this to access the streams
using OpenBCI.Network.Streams;

public class emg_cube : MonoBehaviour
{
    //must include this to access the streams
    //can grab any of the data streams you want
    // (e.g. ExGStream, EMGJoystickStream, AverageBandPowerStream, FFTStream, etc.)
    [SerializeField] private EMGStream Stream;
    public GameObject Cube;

    // Start is called before the first frame update
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {
        // Check if Stream and Channels exist before accessing
        if (Stream != null && Stream.Channels != null && Stream.Channels.Length > 0)
        {
            //Debug.Log(Stream.Channels[0]);

            if (Stream.Channels[0] > 0.3)
            {
                transform.position = new Vector3(transform.position.x, transform.position.y, transform.position.z + 1);
                Debug.Log("backwards");
            }
            else
            {
                transform.position = new Vector3(transform.position.x, transform.position.y, transform.position.z - 1);
                Debug.Log("forwards");
            }
        }
        else
        {
                Debug.Log("Stream or Channels is null");
        }
    }
}