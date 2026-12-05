using UnityEngine;

public class femaleMovementCodes : MonoBehaviour
{
    Animator femaleAnim;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        femaleAnim = GetComponent<Animator>();
    }

    // Update is called once per frame
    void Update()
    {
        float translation = Input.GetAxis("Vertical") * 1 * Time.deltaTime;
        transform.Translate(0,0,translation);

        float rotation = Input.GetAxis("Horizontal") * 1;
        transform.Rotate(0, rotation,0);

        Debug.Log(translation);

        if (translation != 0 || rotation != 0) 
        {

            //idle animation

            femaleAnim.SetInteger("femaleInteger",1);

        } 
        else if (translation ==0 || rotation ==0) 
        {
                //walk animation

                femaleAnim.SetInteger("femaleInteger", 0);
        }

    }
}
