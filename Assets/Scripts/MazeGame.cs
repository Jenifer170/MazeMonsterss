using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class MazeGame : MonoBehaviour
{
    [Header("Configuración del laberinto")]
    [Min(5)] public int columns = 13;
    [Min(5)] public int rows = 11;
    [Min(1)] public int fruitCount = 8;
    [Min(1)] public int playerLives = 3;
    public int randomSeed = 0;

    [Header("Movimiento")]
    public float moveSpeed = 5f;

    [Header("Configuración de enemigos")]
    [Min(0)] public int enemyCount = 4;
    [Min(0.1f)] public float enemySpeed = 1.2f;

    private class Cell
    {
        public bool visited;
        public bool north = true;
        public bool east = true;
        public bool south = true;
        public bool west = true;
    }

    private Cell[,] cells;
    private Transform mazeRoot;
    private Rigidbody2D playerBody;
    private SpriteRenderer playerRenderer;

    private readonly List<GameObject> fruits = new List<GameObject>();
    private readonly HashSet<Vector2Int> occupiedCells =
        new HashSet<Vector2Int>();

    private int score;
    private int lives;

    private bool won;
    private bool lost;
    private bool paused;

    private float lastWallHitTime = -10f;
    private float lastEnemyHitTime = -10f;

    private Sprite whiteSprite;
    private Sprite circleSprite;

    private const float CellSize = 1f;
    private const float WallThickness = 0.14f;

    public bool GameIsOver
    {
        get { return won || lost; }
    }

    private void Awake()
    {
        Time.timeScale = 1f;
        paused = false;
        columns = Mathf.Max(5, columns);
        rows = Mathf.Max(5, rows);
        lives = Mathf.Max(1, playerLives);

        if (randomSeed != 0)
            Random.InitState(randomSeed);

        CreateSprite();
        CreateMaze();
        CreatePlayer();
        CreateFruits();
        CreateEnemies();
        SetupCamera();
    }

    private void CreateSprite()
    {
        Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);

        tex.SetPixel(0, 0, Color.white);
        tex.Apply();

        whiteSprite = Sprite.Create(
            tex,
            new Rect(0, 0, 1, 1),
            new Vector2(0.5f, 0.5f),
            1f
        );

        int size = 64;

        Texture2D circle = new Texture2D(size, size);
        circle.filterMode = FilterMode.Point;

        for (int x = 0; x < size; x++)
        {
            for (int y = 0; y < size; y++)
            {
                float dx = x - size / 2f;
                float dy = y - size / 2f;

                circle.SetPixel(
                    x,
                    y,
                    dx * dx + dy * dy <= 29 * 29
                        ? Color.white
                        : Color.clear
                );
            }
        }

        circle.Apply();

        circleSprite = Sprite.Create(
            circle,
            new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f),
            size
        );
    }

    private void CreateMaze()
    {
        mazeRoot = new GameObject("GeneratedMaze").transform;
        mazeRoot.SetParent(transform, false);

        cells = new Cell[columns, rows];

        for (int x = 0; x < columns; x++)
        {
            for (int y = 0; y < rows; y++)
            {
                cells[x, y] = new Cell();
            }
        }

        Stack<Vector2Int> stack = new Stack<Vector2Int>();

        Vector2Int current = new Vector2Int(0, 0);

        cells[0, 0].visited = true;
        stack.Push(current);

        while (stack.Count > 0)
        {
            current = stack.Peek();

            List<Vector2Int> options = new List<Vector2Int>();

            if (current.y + 1 < rows &&
                !cells[current.x, current.y + 1].visited)
                options.Add(Vector2Int.up);

            if (current.x + 1 < columns &&
                !cells[current.x + 1, current.y].visited)
                options.Add(Vector2Int.right);

            if (current.y - 1 >= 0 &&
                !cells[current.x, current.y - 1].visited)
                options.Add(Vector2Int.down);

            if (current.x - 1 >= 0 &&
                !cells[current.x - 1, current.y].visited)
                options.Add(Vector2Int.left);

            if (options.Count == 0)
            {
                stack.Pop();
                continue;
            }

            Vector2Int direction =
                options[Random.Range(0, options.Count)];

            Vector2Int next = current + direction;

            RemoveWall(current, direction);

            cells[next.x, next.y].visited = true;
            stack.Push(next);
        }

        int extraPaths = columns * rows / 5;

        for (int i = 0; i < extraPaths; i++)
        {
            int x = Random.Range(0, columns);
            int y = Random.Range(0, rows);
            Cell cell = cells[x, y];
            List<Vector2Int> directions = new List<Vector2Int>();

            if (y < rows - 1 && cell.north)
                directions.Add(Vector2Int.up);
            if (x < columns - 1 && cell.east)
                directions.Add(Vector2Int.right);
            if (y > 0 && cell.south)
                directions.Add(Vector2Int.down);
            if (x > 0 && cell.west)
                directions.Add(Vector2Int.left);

            if (directions.Count > 0)
                RemoveWall(new Vector2Int(x, y), directions[Random.Range(0, directions.Count)]);
        }

        CreateBlock(
            "Floor",
            new Vector2(columns * 0.5f, rows * 0.5f),
            new Vector2(columns + 0.2f, rows + 0.2f),
            new Color(0.035f, 0.045f, 0.09f),
            -5,
            false
        );

        for (int x = 0; x <= columns; x++)
        {
            CreateBlock(
                "FloorGrid",
                new Vector2(x, rows * 0.5f),
                new Vector2(0.025f, rows),
                new Color(0.09f, 0.10f, 0.17f),
                -4,
                false
            );
        }

        for (int y = 0; y <= rows; y++)
        {
            CreateBlock(
                "FloorGrid",
                new Vector2(columns * 0.5f, y),
                new Vector2(columns, 0.025f),
                new Color(0.09f, 0.10f, 0.17f),
                -4,
                false
            );
        }

        Color wallColor = new Color(0.32f, 0.25f, 0.48f);

        for (int x = 0; x < columns; x++)
        {
            for (int y = 0; y < rows; y++)
            {
                float cx = x + 0.5f;
                float cy = y + 0.5f;

                Cell c = cells[x, y];

                if (c.north)
                {
                    CreateBlock(
                        "Wall_N",
                        new Vector2(cx, y + 1),
                        new Vector2(CellSize + WallThickness, WallThickness),
                        wallColor,
                        2,
                        true
                    );
                }

                if (c.west)
                {
                    CreateBlock(
                        "Wall_W",
                        new Vector2(x, cy),
                        new Vector2(WallThickness, CellSize + WallThickness),
                        wallColor,
                        2,
                        true
                    );
                }

                if (x == columns - 1 && c.east)
                {
                    CreateBlock(
                        "Wall_E",
                        new Vector2(x + 1, cy),
                        new Vector2(WallThickness, CellSize + WallThickness),
                        wallColor,
                        2,
                        true
                    );
                }

                if (y == 0 && c.south)
                {
                    CreateBlock(
                        "Wall_S",
                        new Vector2(cx, 0),
                        new Vector2(CellSize + WallThickness, WallThickness),
                        wallColor,
                        2,
                        true
                    );
                }
            }
        }
    }

    private void RemoveWall(Vector2Int cell, Vector2Int dir)
    {
        Cell a = cells[cell.x, cell.y];

        Vector2Int n = cell + dir;

        Cell b = cells[n.x, n.y];

        if (dir == Vector2Int.up)
        {
            a.north = false;
            b.south = false;
        }
        else if (dir == Vector2Int.right)
        {
            a.east = false;
            b.west = false;
        }
        else if (dir == Vector2Int.down)
        {
            a.south = false;
            b.north = false;
        }
        else if (dir == Vector2Int.left)
        {
            a.west = false;
            b.east = false;
        }
    }

    private GameObject CreateBlock(
        string objectName,
        Vector2 position,
        Vector2 size,
        Color color,
        int sortingOrder,
        bool collider)
    {
        GameObject go = new GameObject(objectName);

        go.transform.SetParent(mazeRoot, false);
        go.transform.position = position;
        go.transform.localScale = size;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();

        sr.sprite = whiteSprite;
        sr.color = color;
        sr.sortingOrder = sortingOrder;

        if (collider)
            go.AddComponent<BoxCollider2D>();

        return go;
    }

    private void CreatePlayer()
    {
        GameObject go = new GameObject("Player");

        go.transform.position = new Vector3(0.5f, 0.5f, 0f);

        playerRenderer = go.AddComponent<SpriteRenderer>();

        playerRenderer.sprite = circleSprite;
        playerRenderer.color = new Color(0.20f, 0.65f, 1f);
        playerRenderer.sortingOrder = 10;

        go.transform.localScale = new Vector3(0.62f, 0.62f, 1f);

        CreatePlayerEye(go.transform, -0.22f, 0.12f);
        CreatePlayerEye(go.transform, 0.22f, 0.12f);

        playerBody = go.AddComponent<Rigidbody2D>();

        playerBody.gravityScale = 0f;
        playerBody.freezeRotation = true;

        playerBody.collisionDetectionMode =
            CollisionDetectionMode2D.Continuous;

        playerBody.interpolation =
            RigidbodyInterpolation2D.Interpolate;

        CircleCollider2D col =
            go.AddComponent<CircleCollider2D>();

        col.radius = 0.42f;
    }

    private void CreatePlayerEye(
        Transform parent,
        float x,
        float y)
    {
        GameObject eye = new GameObject("Eye");

        eye.transform.SetParent(parent, false);

        eye.transform.localPosition =
            new Vector3(x, y, -0.1f);

        eye.transform.localScale =
            new Vector3(0.20f, 0.27f, 1f);

        SpriteRenderer sr =
            eye.AddComponent<SpriteRenderer>();

        sr.sprite = circleSprite;
        sr.color = Color.white;
        sr.sortingOrder = 11;
    }

    private void CreateFruits()
    {
        List<Vector2Int> available = new List<Vector2Int>();

        for (int x = 0; x < columns; x++)
        {
            for (int y = 0; y < rows; y++)
            {
                if (!(x == 0 && y == 0))
                    available.Add(new Vector2Int(x, y));
            }
        }

        int count = Mathf.Clamp(fruitCount, 1, available.Count);

        for (int i = 0; i < count; i++)
        {
            int index = Random.Range(0, available.Count);

            Vector2Int cell = available[index];

            available.RemoveAt(index);
            occupiedCells.Add(cell);

            GameObject fruit =
                new GameObject("Fruit_" + (i + 1));

            fruit.transform.position = new Vector3(
                cell.x + 0.5f,
                cell.y + 0.5f,
                0f
            );

            GameObject glow = new GameObject("Glow");

            glow.transform.SetParent(fruit.transform, false);
            glow.transform.localPosition = new Vector3(0, 0, 0.1f);
            glow.transform.localScale = Vector3.one * 2.2f;

            SpriteRenderer glowRenderer =
                glow.AddComponent<SpriteRenderer>();

            glowRenderer.sprite = circleSprite;
            glowRenderer.color =
                new Color(0.2f, 1f, 0.1f, 0.20f);

            glowRenderer.sortingOrder = 6;

            fruit.transform.localScale = Vector3.one * 0.38f;

            SpriteRenderer sr =
                fruit.AddComponent<SpriteRenderer>();

            sr.sprite = circleSprite;
            sr.color = new Color(0.25f, 0.9f, 0.08f);
            sr.sortingOrder = 8;

            GameObject stem = new GameObject("Stem");

            stem.transform.SetParent(fruit.transform, false);
            stem.transform.localPosition = new Vector3(0.05f, 0.85f, 0f);
            stem.transform.localScale = new Vector3(0.15f, 0.65f, 1f);

            SpriteRenderer stemRenderer =
                stem.AddComponent<SpriteRenderer>();

            stemRenderer.sprite = whiteSprite;
            stemRenderer.color = new Color(0.35f, 0.22f, 0.08f);
            stemRenderer.sortingOrder = 9;

            GameObject leaf = new GameObject("Leaf");

            leaf.transform.SetParent(fruit.transform, false);
            leaf.transform.localPosition = new Vector3(0.5f, 0.75f, 0f);
            leaf.transform.localScale = new Vector3(0.55f, 0.25f, 1f);

            SpriteRenderer leafRenderer =
                leaf.AddComponent<SpriteRenderer>();

            leafRenderer.sprite = whiteSprite;
            leafRenderer.color = new Color(0.1f, 0.65f, 0.12f);
            leafRenderer.sortingOrder = 9;

            CircleCollider2D trigger =
                fruit.AddComponent<CircleCollider2D>();

            trigger.isTrigger = true;

            fruit.AddComponent<FruitPickup>().Initialize(this);

            fruits.Add(fruit);
        }
    }

    private void CreateEnemies()
    {
        List<Vector2Int> available = new List<Vector2Int>();

        for (int x = 0; x < columns; x++)
        {
            for (int y = 0; y < rows; y++)
            {
                Vector2Int cell = new Vector2Int(x, y);

                if (!(x == 0 && y == 0) &&
                    !occupiedCells.Contains(cell))
                {
                    available.Add(cell);
                }
            }
        }

        int count = Mathf.Clamp(enemyCount, 0, available.Count);

        for (int i = 0; i < count; i++)
        {
            int index = Random.Range(0, available.Count);

            Vector2Int cell = available[index];

            available.RemoveAt(index);
            occupiedCells.Add(cell);

            GameObject enemy =
                new GameObject("Enemy_" + (i + 1));

            enemy.transform.position = new Vector3(
                cell.x + 0.5f,
                cell.y + 0.5f,
                0f
            );

            enemy.transform.localScale =
                Vector3.one * 0.55f;

            SpriteRenderer sr =
                enemy.AddComponent<SpriteRenderer>();

            sr.sprite = circleSprite;
            sr.color = new Color(1f, 0.12f, 0.18f);
            sr.sortingOrder = 10;

            CreateEnemyEye(enemy.transform, -0.22f, 0.12f);
            CreateEnemyEye(enemy.transform, 0.22f, 0.12f);

            Rigidbody2D enemyBody =
                enemy.AddComponent<Rigidbody2D>();

            enemyBody.bodyType = RigidbodyType2D.Kinematic;
            enemyBody.gravityScale = 0f;
            enemyBody.freezeRotation = true;

            enemyBody.interpolation =
                RigidbodyInterpolation2D.Interpolate;

            enemyBody.collisionDetectionMode =
                CollisionDetectionMode2D.Continuous;

            CircleCollider2D collider =
                enemy.AddComponent<CircleCollider2D>();

            collider.isTrigger = false;
            collider.radius = 0.5f;

            EnemyDamage enemyScript =
                enemy.AddComponent<EnemyDamage>();

            enemyScript.Initialize(this, cell, enemySpeed);
        }
    }

    private void CreateEnemyEye(
        Transform parent,
        float x,
        float y)
    {
        GameObject eye = new GameObject("EnemyEye");

        eye.transform.SetParent(parent, false);

        eye.transform.localPosition =
            new Vector3(x, y, -0.1f);

        eye.transform.localScale =
            new Vector3(0.20f, 0.27f, 1f);

        SpriteRenderer sr =
            eye.AddComponent<SpriteRenderer>();

        sr.sprite = circleSprite;
        sr.color = Color.white;
        sr.sortingOrder = 11;
    }

    public Vector2Int GetEnemyNextCell(
        Vector2Int current,
        Vector2Int previous)
    {
        List<Vector2Int> options = new List<Vector2Int>();

        Cell c = cells[current.x, current.y];

        if (!c.north && current.y + 1 < rows)
            options.Add(current + Vector2Int.up);

        if (!c.south && current.y - 1 >= 0)
            options.Add(current + Vector2Int.down);

        if (!c.east && current.x + 1 < columns)
            options.Add(current + Vector2Int.right);

        if (!c.west && current.x - 1 >= 0)
            options.Add(current + Vector2Int.left);

        if (options.Count > 1 && previous.x >= 0)
            options.Remove(previous);

        if (options.Count == 0)
            return previous.x >= 0 ? previous : current;

        return options[Random.Range(0, options.Count)];
    }

    public void HitByEnemy()
    {
        if (playerBody == null || won || lost)
            return;

        if (Time.time - lastEnemyHitTime < 1.5f)
            return;

        lastEnemyHitTime = Time.time;

        lives--;

        playerBody.position = new Vector2(0.5f, 0.5f);
        playerBody.linearVelocity = Vector2.zero;

        if (lives <= 0)
            lost = true;
    }

    private void SetupCamera()
    {
        Camera cam = Camera.main;

        if (cam == null)
        {
            GameObject cameraObject =
                new GameObject("Main Camera");

            cameraObject.tag = "MainCamera";

            cam = cameraObject.AddComponent<Camera>();
        }

        cam.orthographic = true;

        cam.transform.position = new Vector3(
            columns * 0.5f,
            rows * 0.5f,
            -10f
        );

        cam.backgroundColor =
            new Color(0.015f, 0.02f, 0.045f);

        cam.clearFlags = CameraClearFlags.SolidColor;

        float sizeY = rows * 0.5f + 0.7f;

        float sizeX =
            (columns * 0.5f + 0.7f) /
            Mathf.Max(0.1f, cam.aspect);

        cam.orthographicSize = Mathf.Max(sizeY, sizeX);
    }

    private void FixedUpdate()
    {
        if (playerBody == null || won || lost || paused)
            return;

        Vector2 input = Vector2.zero;

        Keyboard keyboard = Keyboard.current;

        if (keyboard != null)
        {
            if (keyboard.leftArrowKey.isPressed ||
                keyboard.aKey.isPressed)
                input.x -= 1;

            if (keyboard.rightArrowKey.isPressed ||
                keyboard.dKey.isPressed)
                input.x += 1;

            if (keyboard.downArrowKey.isPressed ||
                keyboard.sKey.isPressed)
                input.y -= 1;

            if (keyboard.upArrowKey.isPressed ||
                keyboard.wKey.isPressed)
                input.y += 1;
        }

        input = input.normalized;

        playerBody.linearVelocity = input * moveSpeed;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (playerBody == null || won || lost)
            return;

        if (collision.collider != null &&
            collision.collider.gameObject.name.StartsWith("Wall_") &&
            Time.time - lastWallHitTime > 1.0f)
        {
            lastWallHitTime = Time.time;

            lives--;

            playerBody.position = new Vector2(0.5f, 0.5f);
            playerBody.linearVelocity = Vector2.zero;

            if (lives <= 0)
                lost = true;
        }
    }

    public void CollectFruit(GameObject fruit)
    {
        if (fruit == null || won || lost)
            return;

        fruits.Remove(fruit);

        Destroy(fruit);

        score++;

        if (fruits.Count == 0)
            won = true;
    }

    private void OnGUI()
    {
        GUIStyle hud = new GUIStyle(GUI.skin.box);

        hud.fontSize = Mathf.Max(16, Screen.height / 32);
        hud.alignment = TextAnchor.MiddleLeft;
        hud.normal.textColor = Color.white;

        GUI.Box(
            new Rect(12, 12, 360, 54),
            "  Frutas: " + score +
            " / " + (score + fruits.Count) +
            "     Vidas: " + lives,
            hud
        );

        if (!won && !lost)
        {
            if (GUI.Button(
                new Rect(Screen.width - 150, 15, 130, 45),
                paused ? "Play" : "Pausar"))
            {
                paused = !paused;
                Time.timeScale = paused ? 0f : 1f;
            }
        }

        if (GUI.Button(
            new Rect(Screen.width - 300, 15, 130, 45),
            "Salir del juego"))
        {
            SalirDelJuego();
        }

        if (paused)
        {
            GUIStyle pauseStyle = new GUIStyle(GUI.skin.box);
            pauseStyle.fontSize = Mathf.Max(28, Screen.height / 20);
            pauseStyle.alignment = TextAnchor.MiddleCenter;
            pauseStyle.normal.textColor = Color.yellow;

            GUI.Box(
                new Rect(Screen.width * 0.3f, Screen.height * 0.4f,
                Screen.width * 0.4f, 100),
                "JUEGO PAUSADO",
                pauseStyle
            );
        }

        GUIStyle hint = new GUIStyle(GUI.skin.label);

        hint.fontSize = Mathf.Max(14, Screen.height / 45);
        hint.alignment = TextAnchor.MiddleCenter;
        hint.normal.textColor = Color.white;

        GUI.Label(
            new Rect(0, Screen.height - 42, Screen.width, 30),
            "Flechas o WASD para moverte | Recoge las frutas y evita los monstruos",
            hint
        );

        if (won || lost)
        {
            GUIStyle end = new GUIStyle(GUI.skin.box);

            end.fontSize = Mathf.Max(30, Screen.height / 18);
            end.alignment = TextAnchor.MiddleCenter;

            end.normal.textColor = won
                ? Color.yellow
                : new Color(1f, 0.4f, 0.4f);

            GUI.Box(
                new Rect(
                    Screen.width * 0.2f,
                    Screen.height * 0.35f,
                    Screen.width * 0.6f,
                    Screen.height * 0.25f
                ),
                won
                    ? "¡Laberinto completado!"
                    : "¡Juego terminado!",
                end
            );

            if (GUI.Button(
                new Rect(
                    Screen.width * 0.4f,
                    Screen.height * 0.62f,
                    Screen.width * 0.2f,
                    45
                ),
                "Reiniciar"))
            {
                Time.timeScale = 1f;
                UnityEngine.SceneManagement.SceneManager.LoadScene(
                    UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex
                );
            }
        }
    }

    private void SalirDelJuego()
    {
        Time.timeScale = 1f;
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;

        if (whiteSprite != null)
            Destroy(whiteSprite);

        if (circleSprite != null)
            Destroy(circleSprite);
    }
}

public class FruitPickup : MonoBehaviour
{
    private MazeGame game;

    public void Initialize(MazeGame owner)
    {
        game = owner;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (game != null &&
            other.GetComponent<Rigidbody2D>() != null &&
            other.gameObject.name == "Player")
        {
            game.CollectFruit(gameObject);
        }
    }
}

public class EnemyDamage : MonoBehaviour
{
    private MazeGame game;
    private Rigidbody2D enemyBody;

    private Vector2Int currentCell;
    private Vector2Int previousCell = new Vector2Int(-1, -1);
    private Vector2Int targetCell;

    private float speed;

    private void Awake()
    {
        enemyBody = GetComponent<Rigidbody2D>();
    }

    public void Initialize(
        MazeGame owner,
        Vector2Int startCell,
        float enemySpeed)
    {
        game = owner;
        speed = enemySpeed;

        currentCell = startCell;

        targetCell = game.GetEnemyNextCell(
            currentCell,
            previousCell
        );
    }

    private void FixedUpdate()
    {
        if (game == null || enemyBody == null || game.GameIsOver)
            return;

        Vector2 targetPosition = new Vector2(
            targetCell.x + 0.5f,
            targetCell.y + 0.5f
        );

        Vector2 newPosition = Vector2.MoveTowards(
            enemyBody.position,
            targetPosition,
            speed * Time.fixedDeltaTime
        );

        enemyBody.MovePosition(newPosition);

        if (Vector2.Distance(newPosition, targetPosition) < 0.02f)
        {
            enemyBody.position = targetPosition;

            previousCell = currentCell;
            currentCell = targetCell;

            targetCell = game.GetEnemyNextCell(
                currentCell,
                previousCell
            );
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (game == null || game.GameIsOver)
            return;

        if (collision.gameObject.name == "Player")
        {
            game.HitByEnemy();
        }
    }
}
