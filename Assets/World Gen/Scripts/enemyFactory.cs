using UnityEngine;
using VirtualWorlds.FSM;

public class enemyFactory : MonoBehaviour
{

    [SerializeField]
    private PlayerController player;
    [SerializeField]
    private InputHandler playerInput;

    [SerializeField]
    public Eyeball eyeball;

    [SerializeField]
    public Stalker stalker;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        eyeball.player = player;

        makeEyeball();
       /* Stalker newstalker = Instantiate(stalker);
        newstalker.transform.position = new Vector3(5, 1, 0);
        */
    }

    public void makeEyeball()
    {
        Eyeball newBall = Instantiate(eyeball);
        newBall.transform.position = new Vector3(0, 1, 0);
    }


    // Update is called once per frame
    void Update()
    {
        
    }
}
