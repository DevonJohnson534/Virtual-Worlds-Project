using BuildingGen;
using System.Collections;
using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.Rendering;
using Voronoi;

public class CellHandler : MonoBehaviour
{
    public float boundDistance;
    public int numberOfCells;
    public float minDistance;
    public float StreetThickness = 4f;

    public Material streetMaterial;
    public GameObject[] prefabs;

    public List<Voronoi.Cell> cells;
    private List<Voronoi.Cell> streetCells;
    private List<Vector3> spawnLocations = new List<Vector3>();

    public NavMeshSurface nav;

    [SerializeField]
    EnemyFactory spawner;

    public Camera generationCam;
    public GameObject playerObject;
    public Camera playerCam;

    private bool doneGenerating = false;


    void Start()
    {
		  playerObject.SetActive(false);
        generationCam.enabled = true;

		  StartCoroutine(Generate());
	 }

	//fog stuff copy pasted from here https://discussions.unity.com/t/how-do-i-turn-off-fog-on-a-specific-camera-using-urp/903128/12
	// Unity calls this method automatically when it enables this component
	private void OnEnable()
	{
		// Add WriteLogMessage as a delegate of the RenderPipelineManager.beginCameraRendering event
		RenderPipelineManager.beginCameraRendering += BeginRender;
		RenderPipelineManager.endCameraRendering += EndRender;
	}

	// Unity calls this method automatically when it disables this component
	private void OnDisable()
	{
		// Remove WriteLogMessage as a delegate of the  RenderPipelineManager.beginCameraRendering event
		RenderPipelineManager.beginCameraRendering -= BeginRender;
		RenderPipelineManager.endCameraRendering -= EndRender;
	}

	void BeginRender(ScriptableRenderContext context, Camera camera)
	{
		if (camera.name == "GenerationCamera")
		{
         //Debug.Log("fog off");
			RenderSettings.fog = false;
		}
	}
	void EndRender(ScriptableRenderContext context, Camera camera)
	{
		if (camera.name == "GenerationCamera")
		{
			//Debug.Log("fog on");
			RenderSettings.fog = true;
		}
	}
   //end fog stuff

	private IEnumerator Generate()
   {
      //was in Awake()
		Vector2 outerBounds = new Vector2(boundDistance, boundDistance);
		List<Vector2> Points = RandomPoints.getRandomPoints(outerBounds, numberOfCells, minDistance);

		VoronoiDiagram voronoi = new VoronoiDiagram(boundDistance);
		cells = voronoi.getCells(Points);

		Streets streets = new Streets(StreetThickness, streetMaterial);
		streetCells = streets.buildStreets(cells);
		yield return null;

		//was in Start()
		int limit = (int)(Mathf.Min(streetCells.Count, 20));

		for (int i = 1; i < limit; i++)
		{
			yield return StartCoroutine(populateCell(streetCells[i])); //start coroutine purgatory
		}

		nav.BuildNavMesh();

		determineSpawnPoints();
		print(spawnLocations.Count);

		doneGenerating = true;

		playerObject.SetActive(true);
		generationCam.enabled = false;
      generationCam.gameObject.SetActive(false);
	}

    private void Update()
    {
        if (!doneGenerating) return;
        foreach (Vector3 position in spawnLocations)
        {
            spawner.makeEnemy(position);
        }
    }


    private IEnumerator populateCell(Voronoi.Cell c)
    {
        List<Voronoi.Cell> plots = CellBuildings.getConstructionZones(c);

        foreach (Voronoi.Cell plot in plots)
        {

            Line[] sides = plot.boundaries;
            Vector3 origin = new Vector3(plot.getCenter().x, 1, plot.getCenter().y);

            int x = Mathf.FloorToInt((plot.boundaries[0].getLength() - 2) / 2);
            int y = Random.Range(7, 23);
            int z = Mathf.FloorToInt((plot.boundaries[1].getLength() - 2) / 2);

            float rotationY = 180 - Mathf.Rad2Deg * Mathf.Atan2(plot.boundaries[0].getDirection().y, plot.boundaries[0].getDirection().x);
            Quaternion rotation = Quaternion.Euler(0f, rotationY, 0f);
            
            bool small = (x <= 5 && z <= 5);
            int beginIndex = small ? 0 : 2;
            int prefabIndex = (int)Random.Range(beginIndex, prefabs.Length);

            GameObject instantiated = Instantiate(prefabs[prefabIndex], origin, rotation);
            Vector3Int dimensions = new Vector3Int(x, y, z);
            yield return StartCoroutine(instantiated.GetComponent<BuildingGenerator>().StartGeneration(dimensions));
        }
    }


    private void addToNavmesh(GameObject go)
    {
        nav.BuildNavMesh();
    }


    private void determineSpawnPoints()
    {
        foreach (Voronoi.Cell c in cells)
        {
            Vector2[] corners2D = c.asCorners();

            foreach(Vector2 corner in corners2D)
            {
                Vector3 corner3D = new Vector3(corner.x, 1, corner.y);

                if(!spawnLocations.Contains(corner3D))
                {
                    spawnLocations.Add(corner3D);
                }

            }
            

        }
    }

    private void placeEnemy(Vector3 position)
    {
        return;
    }

    private void placeLoot(Vector3 position)
    {
        return;
    }

}
