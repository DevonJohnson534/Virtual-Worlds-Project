using UnityEngine;
using UnityEngine.UIElements;
using VirtualWorlds.FSM;

public class EnemyFactory : MonoBehaviour
{

    [SerializeField]
    private PlayerController player;
    [SerializeField]
    private InputHandler playerInput;

    [SerializeField]
    public Eyeball eyeball;

    [SerializeField]
    public Stalker stalker;

    private Vector3 lastPos = Vector3.zero;
    private int enemyLimit = 5;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        eyeball.player = player;

       /* Stalker newstalker = Instantiate(stalker);
        newstalker.transform.position = new Vector3(5, 1, 0);
        */
    }


    public bool makeEnemy(Vector3 pos)
    {

        int enemyCount = transform.childCount;
        Vector3 charPos = player.transform.position;

        if (Vector3.Distance(lastPos, charPos) > 64 || lastPos == Vector3.zero)
        {
            if (Vector3.Distance(charPos, pos) <= 32 && enemyCount < enemyLimit)
            {
                if (Random.Range(0, 9) <= 6)
                {
                    makeEyeball(pos);
                }
                else
                {
                    makeStalker(pos);
                }

                lastPos = charPos;
                return true;
            }
        }

        return false;
    }

    public void makeEyeball(Vector3 pos)
    {
        Eyeball newBall = Instantiate(eyeball);
        newBall.transform.parent = transform;
        newBall.transform.position = pos;
    }


    public void makeStalker(Vector3 pos)
    {
        Stalker newguy = Instantiate(stalker);
        newguy.transform.parent = transform;
        newguy.transform.position = pos;
    }
}
