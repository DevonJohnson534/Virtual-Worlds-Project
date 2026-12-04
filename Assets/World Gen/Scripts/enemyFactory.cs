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
    public Camera playerCamera;

    [SerializeField]
    public Eyeball eyeball;

    [SerializeField]
    public Stalker stalker;

    public float spawnRateSeconds;
    private float lastSpawned = 0f;
    public int enemyLimit;
    private int stalkercount = 0;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        eyeball.player = player;
        stalker.player = player;
        stalker.playerCamera = playerCamera;
        stalker.playerInput = playerInput;
    }


    public bool makeEnemy(Vector3 pos)
    {

        int enemyCount = transform.childCount;
        Vector3 charPos = player.transform.position;

        if(Time.time - lastSpawned < spawnRateSeconds)
        {
            return false;
        }

        if (Vector3.Distance(charPos, pos) <= 64 && enemyCount < enemyLimit)
        {
            if (Random.Range(0, 9) <= 6 || stalkercount == 1)
            {
                makeEyeball(pos);
            }
            else
            {
                makeStalker(pos);
                stalkercount++;
            }

            lastSpawned = Time.time;

            return true;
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
        newguy.playerCamera = playerCamera;
        newguy.player = player;
        newguy.playerInput = playerInput;
    }
}
