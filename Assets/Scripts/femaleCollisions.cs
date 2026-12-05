using UnityEngine;

public class femaleCollisions : MonoBehaviour
{
    public GameObject infobox1;

    void Start()
    {

    }

    void Update()
    {

    }

    void OnCollisionEnter(Collision col)
    {
        if (col.gameObject.name == "box1")
        {
            // make info box appear
            infobox1.SetActive(true);
        }
    }

    void OnCollisionExit(Collision col)
    {
        if (col.gameObject.name == "box1")
        {
            // make info box disappear
            infobox1.SetActive(false);
        }
    }
}
