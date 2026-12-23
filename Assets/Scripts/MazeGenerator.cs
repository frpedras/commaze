using System.Collections.Generic;
using UnityEngine;

public class MazeGenerator : MonoBehaviour
{
    public string GeneratedWord { get; private set; }

    public int width = 10; // Width of the maze
    public int height = 10; // Height of the maze
    public int signs = 7; // Number of signs in the maze
    [SerializeField, Min(0)] private int decorationCount = 10;
    public GameObject wallPrefab; // Prefab for walls
    public GameObject floorPrefab; // Prefab for floor

    public GameObject playerPrefab;
    public GameObject signsPrefab;

    private bool[,] visited; // 2D array to track visited cells
    private int gridWidth;
    private int gridHeight;
    private List<Transform> createdSigns = new List<Transform>();
    private System.Random rand = new System.Random();
    private const string Letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
    private static readonly string[] Symbols =
    {
        "▲", "△", "▼", "▽", "◀", "◁", "▶", "▷", "■", "□", "◆", "◇", "●", "○",
        "★", "☆", "✦", "✧", "✚", "✜", "✤", "✥", "✿", "❀", "☀", "☼", "☾", "☽",
        "♠", "♣", "♥", "♦", "◈", "◎", "◉", "◌", "◍", "◐", "◑", "◒", "◓", "◔",
        "⬟", "⬢", "⬣", "⬡", "⬠", "⬥", "⬦", "⬧", "⬨", "⬩", "⬪", "⬫"
    };

    Vector2Int[] directions = { // Define possible directions (Right, Left, Up, Down)
            new Vector2Int(1, 0), 
            new Vector2Int(-1, 0), 
            new Vector2Int(0, 1), 
            new Vector2Int(0, -1) 
        };

    private void Awake()
    {
        MazeIntroScreen.Show(gameObject.scene.name);
    }

    void Start()
    {
        GenerateMaze();
        SetupSigns();
    }

    private void GenerateMaze()
    {
        gridWidth = width + 2;
        gridHeight = height + 2;
        visited = new bool[gridWidth, gridHeight]; // Initialize the visited array with an outer wall ring

        // Find a valid start cell in the interior for both odd and even sizes
        var midX = Mathf.RoundToInt(width / 2f) + 1;
        var midY = Mathf.RoundToInt(height / 2f) + 1;

        CreateMaze(midX, midY); // Start the maze generation from mid

        DrawMaze(); // Draw the maze based on the visited cells

        if (SetupPlayerAndSigns(midX, midY)){
            //Start Game
        }
        else {
            //Draw another maze
            Debug.Log("Failed to set all signs!!!");
        }


    }

    private bool SetupPlayerAndSigns(int midX, int midY)
    {
        GameObject player = Instantiate(playerPrefab, new Vector3(midX*2f, 1f, midY*2f), Quaternion.identity); //Instantiate player in the middle of maze
        PlayerController playerController = player.GetComponent<PlayerController>();
        if (playerController == null)
        {
            playerController = player.AddComponent<PlayerController>();
        }

        int signsSet = 0;
        bool[,] outPos = new bool[gridWidth, gridHeight];

        int attemped = 0;
        while (signsSet < signs && attemped < 10000){
            int x = UnityEngine.Random.Range(1, gridWidth - 1);
            int y = UnityEngine.Random.Range(1, gridHeight - 1);
            if (visited[x, y] && !outPos[x,y] && IsInCorner(x,y)){
                GameObject s = Instantiate(signsPrefab, new Vector3(x*2f, 0.5f, y*2f), Quaternion.identity); //Instantiate sign at random position
                createdSigns.Add(s.transform);
                RotateTowardsClearPath(x , y, s);
                outPos[x,y] = true;
                signsSet++;
                attemped = 0;
            }
            else
                attemped++; //fail safe
        }

        if (playerController != null)
        {
            playerController.SetMaze(visited, gridWidth, gridHeight);
            playerController.SetSigns(createdSigns);
        }

        MazeDecorations.Scatter(visited, outPos, new Vector2Int(midX, midY), transform, decorationCount);
        return signsSet == signs;
    }

    private void CreateMaze(int x, int y)
    {
        visited[x, y] = true; // Mark the current cell as visited

        // Shuffle directions for randomness
        Shuffle(directions);

        foreach (var direction in directions)
        {
            int nx = x + direction.x * 2; // Calculate new x position
            int ny = y + direction.y * 2; // Calculate new y position

            // Check if the neighbor is within bounds and not visited
            if (IsInBounds(nx, ny) && !visited[nx, ny])
            {
                // Remove the wall between the current cell and the neighbor
                visited[x + direction.x,y + direction.y] = true; // Mark wall removal (neighbor cell)
                CreateMaze(nx, ny); // Recursively create the maze from the new cell
            }
        }
    }

    private void DrawMaze()
    {
        var walls = new GameObject("Walls");
        var floors = new GameObject("Floors");
        for (int x = 0; x < gridWidth; x++)
        {
            for (int y = 0; y < gridHeight; y++)
            {
                if (!visited[x, y]) // If not visited, place a wall
                {
                    GameObject wall = Instantiate(wallPrefab, new Vector3(x * 2, 1, y * 2), Quaternion.identity, walls.transform);
                    bool forest = wall.TryGetComponent<ForestWallCrown>(out var crown);
                    bool snowy = wall.TryGetComponent<SnowyWall>(out var snowyWall);
                    bool library = wall.TryGetComponent<LibraryWall>(out var libraryWall);
                    bool cafe = wall.TryGetComponent<CafeWall>(out var cafeWall);
                    bool pyramid = wall.TryGetComponent<PyramidWall>(out var pyramidWall);
                    if (forest || snowy || library || cafe || pyramid)
                    {
                        int mask = 0;
                        if (IsWall(x + 1, y)) mask |= 1;
                        if (IsWall(x - 1, y)) mask |= 2;
                        if (IsWall(x, y + 1)) mask |= 4;
                        if (IsWall(x, y - 1)) mask |= 8;
                        if (IsWall(x + 1, y + 1)) mask |= 16;
                        if (IsWall(x - 1, y + 1)) mask |= 32;
                        if (IsWall(x + 1, y - 1)) mask |= 64;
                        if (IsWall(x - 1, y - 1)) mask |= 128;
                        if (forest) crown.SetNeighbors(mask);
                        if (snowy) snowyWall.SetNeighbors(mask);
                        if (library) libraryWall.SetNeighbors(mask);
                        if (cafe) cafeWall.SetNeighbors(mask);
                        if (pyramid) pyramidWall.SetNeighbors(mask);
                    }
                }
                else // If visited, place a floor
                {
                    Instantiate(floorPrefab, new Vector3(x * 2, 0, y * 2), Quaternion.identity, floors.transform);
                }
            }
        }
    }

    private bool IsWall(int x, int y)
    {
        return x >= 0 && y >= 0 && x < gridWidth && y < gridHeight && !visited[x, y];
    }

    public bool IsOpenCell(int x, int y)
    {
        return visited != null && x >= 0 && y >= 0 && x < gridWidth && y < gridHeight && visited[x, y];
    }

    private bool IsInBounds(int x, int y)
    {
        return x > 0 && x < gridWidth - 1 && y > 0 && y < gridHeight - 1; // Keep the outer border as walls
    }

    private void Shuffle(Vector2Int[] array)
    {
        for (int i = array.Length - 1; i > 0; i--)
        {
            int j = rand.Next(i + 1); // Random index
            Vector2Int temp = array[i];
            array[i] = array[j];
            array[j] = temp; // Swap
        }
    }

    private bool IsInCorner(int x, int y){

        int paths = 0;
        foreach (Vector2Int v in directions){
            if (visited[x + v.x, y + v.y])
                paths++;
        }

        return paths == 1;
    }

    private void RotateTowardsClearPath(int x, int y, GameObject s){
        foreach (Vector2Int v in directions){
            if (visited[x + v.x, y + v.y])
                if (v.x == 1) //Right
                    s.transform.Rotate(0f, 90f, 0f);
                else if (v.x == -1) //Left
                    s.transform.Rotate(0f, -90f, 0f);
                else if (v.y == -1) //Down
                    s.transform.Rotate(0f, 180f, 0f);
        }
            
    }

    private void SetupSigns()
    {
        string word = GenerateRandomWord(Mathf.Max(0, createdSigns.Count - 1));
        GeneratedWord = word;
        Dictionary<char, string> symbolMap = CreateSymbolMap(word);
        Debug.Log($"Generated word: {word}");

        int counter = 0;
        foreach (Transform sign in createdSigns)
        {
            var signText = sign.Find("Text").GetComponent<TMPro.TextMeshPro>();
            if (counter == createdSigns.Count - 1)
                signText.SetText(EncodeWord(word, symbolMap));
            else
                signText.SetText(word[counter] + " = " + symbolMap[word[counter]]);
            counter++;
        }
    }

    private Dictionary<char, string> CreateSymbolMap(string word)
    {
        List<string> availableSymbols = new List<string>(Symbols);
        Dictionary<char, string> symbolMap = new Dictionary<char, string>();

        foreach (char letter in word)
        {
            if (symbolMap.ContainsKey(letter))
                continue;

            if (availableSymbols.Count == 0)
                throw new System.InvalidOperationException("There are not enough symbols for this word.");

            int symbolIndex = rand.Next(availableSymbols.Count);
            symbolMap[letter] = availableSymbols[symbolIndex];
            availableSymbols.RemoveAt(symbolIndex);
        }

        return symbolMap;
    }

    private string EncodeWord(string word, Dictionary<char, string> symbolMap)
    {
        System.Text.StringBuilder encodedWord = new System.Text.StringBuilder();

        foreach (char letter in word)
            encodedWord.Append(symbolMap[letter]);

        return encodedWord.ToString();
    }

    public string GenerateRandomWord(int numberOfLetters)
    {
        if (numberOfLetters < 0)
            throw new System.ArgumentOutOfRangeException(nameof(numberOfLetters), "The number of letters cannot be negative.");

        char[] word = new char[numberOfLetters];
        for (int i = 0; i < word.Length; i++)
            word[i] = Letters[rand.Next(Letters.Length)];

        return new string(word);
    }
}
