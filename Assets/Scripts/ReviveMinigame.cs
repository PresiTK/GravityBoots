using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class ReviveMinigame : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] Camera minigameCamera;
    [SerializeField] Camera gameplayCamera;
    [SerializeField] Transform heart;
    [SerializeField] Transform heartFill;
    [SerializeField] Sprite cellSprite;
    [SerializeField] Sprite bulletSprite;

    [Header("Reglas")]
    [SerializeField] float duration = 60f;
    [SerializeField] int scoreToRevive = 100;
    [SerializeField] int killPoints = 10;
    [SerializeField] int hitPenalty = 5;

    [Header("Corazón")]
    [SerializeField] float heartSpeed = 7f;
    [SerializeField] float heartRadius = 0.75f;
    [Tooltip("Distancia del corazón al borde izquierdo de la pantalla.")]
    [SerializeField] float heartLeftMargin = 1.5f;
    [SerializeField] float heartFillMaxScale = 0.85f;

    [Header("Disparo")]
    [SerializeField] float bulletSpeed = 14f;
    [SerializeField] float fireCooldown = 0.15f;
    [SerializeField] float bulletRadius = 0.1f;

    [Header("Glóbulos rojos")]
    [SerializeField] float cellRadius = 0.35f;
    [SerializeField] float cellSpeedMin = 1.5f;
    [SerializeField] float cellSpeedMax = 3f;
    [Tooltip("Cuánto corrigen los bichos su altura para ir hacia el corazón.")]
    [SerializeField] float cellHoming = 1.2f;
    [SerializeField] float spawnIntervalStart = 1.1f;
    [SerializeField] float spawnIntervalEnd = 0.4f;
    [Tooltip("Cada cuántos segundos dispara cada glóbulo rojo hacia el corazón.")]
    [SerializeField] float redShootInterval = 3f;
    [SerializeField] float redBulletSpeed = 6f;
    [SerializeField] float redBulletRadius = 0.12f;
    [SerializeField] Color redBulletColor = new Color(1f, 0.35f, 0.3f);
    [Tooltip("Puntos que pierdes si te da una bala de un glóbulo rojo.")]
    [SerializeField] int redBulletPenalty = 3;

    [Header("Glóbulos blancos")]
    [Tooltip("Aparecen a partir de esta muerte.")]
    [SerializeField] int whiteFromDeath = 2;
    [SerializeField, Range(0f, 1f)] float whiteChance = 0.3f;
    [SerializeField] float whiteRadius = 0.45f;
    [SerializeField] float whiteSpeedMin = 0.8f;
    [SerializeField] float whiteSpeedMax = 1.4f;
    [SerializeField] int whiteHealth = 3;
    [Tooltip("Velocidad con la que se lanzan a por el corazón al pasar la mitad de la pantalla.")]
    [SerializeField] float whiteChargeSpeed = 10f;
    [SerializeField] Color whiteColor = new Color(0.95f, 0.95f, 1f);
    [SerializeField] Color whiteChargeColor = new Color(1f, 0.7f, 0.7f);

    [Header("Bacterias")]
    [Tooltip("Aparecen a partir de esta muerte.")]
    [SerializeField] int bacteriaFromDeath = 3;
    [SerializeField, Range(0f, 1f)] float bacteriaChance = 0.25f;
    [SerializeField] float bacteriaRadius = 0.3f;
    [SerializeField] float bacteriaSpeedMin = 1.8f;
    [SerializeField] float bacteriaSpeedMax = 2.6f;
    [SerializeField] int bacteriaHealth = 2;
    [SerializeField] Color bacteriaColor = new Color(0.45f, 0.85f, 0.3f);
    [Tooltip("Cuánto más que los glóbulos rojos persiguen tu altura.")]
    [SerializeField] float bacteriaHoming = 4f;
    [Tooltip("Cada bacteria pegada alarga el tiempo entre disparos en esta fracción.")]
    [SerializeField] float bacteriaFireSlow = 0.35f;
    [Tooltip("Cada bacteria pegada multiplica la velocidad del corazón por este valor.")]
    [SerializeField, Range(0.1f, 1f)] float bacteriaMoveSlow = 0.8f;
    [Tooltip("Con estas bacterias pegadas o más, el corazón va perdiendo vida.")]
    [SerializeField] int bacteriaDrainCount = 4;
    [SerializeField] float bacteriaDrainInterval = 3f;
    [SerializeField] int bacteriaDrainAmount = 1;

    [Header("Desgaste por muerte")]
    [Tooltip("A partir de esta muerte el corazón pierde vida solo (sin bajar de 0).")]
    [SerializeField] int passiveDrainFromDeath = 4;
    [SerializeField] float passiveDrainInterval = 2f;
    [SerializeField] int passiveDrainAmount = 1;

    [Header("Tiempo por muerte")]
    [Tooltip("A partir de esta muerte el minijuego dura menos.")]
    [SerializeField] int timeCutFromDeath = 5;
    [Tooltip("Segundos menos por cada muerte desde la indicada.")]
    [SerializeField] float timeCutPerDeath = 10f;
    [Tooltip("Desde esta muerte el tiempo ya no baja más.")]
    [SerializeField] int timeCutUntilDeath = 7;

    [Header("Velocidad por muerte")]
    [Tooltip("A partir de esta muerte todos los bichos van más rápido.")]
    [SerializeField] int speedUpFromDeath = 5;
    [Tooltip("Velocidad extra por cada muerte desde la indicada (0.35 = +35% por muerte).")]
    [SerializeField] float speedUpPerDeath = 0.35f;

    [Header("Final secreto")]
    [Tooltip("Derrotas seguidas sin disparar ni una vez que arman el desgarro para la siguiente partida.")]
    [SerializeField] int silentLossesToTear = 3;

    static int silentLossStreak;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => silentLossStreak = 0;

    enum Kind { RedCell, WhiteCell, Bacteria }

    class Enemy
    {
        public Kind kind;
        public Transform t;
        public SpriteRenderer sr;
        public Color color;
        public Vector2 velocity;
        public float speed;
        public float radius;
        public int health;
        public float flash;
        public float phase;
        public float shootTimer;
        public bool charging;
        public bool attached;
        public Vector2 attachOffset;
    }

    class Bullet
    {
        public Transform t;
        public Vector2 velocity;
    }

    readonly List<Enemy> enemies = new List<Enemy>();
    readonly List<Bullet> bullets = new List<Bullet>();
    readonly List<Bullet> enemyBullets = new List<Bullet>();
    Action onWin;
    Action onLose;
    int shotsThisRound;
    float spawnTimer;
    float fireTimer;
    float drainTimer;
    float passiveDrainTimer;
    float roundDuration;
    float hitFlash;
    SpriteRenderer heartRenderer;
    Color heartColor;

    public bool IsRunning { get; private set; }
    public int Score { get; private set; }
    public float TimeLeft { get; private set; }
    public int Deaths { get; private set; }
    public int AttachedBacteria { get; private set; }

    Vector2 Center => transform.position;
    float HalfHeight => minigameCamera.orthographicSize;
    float HalfWidth => minigameCamera.orthographicSize * minigameCamera.aspect;
    float HeartX => Center.x - HalfWidth + heartLeftMargin;
    float SpeedMultiplier => Deaths >= speedUpFromDeath ? 1f + speedUpPerDeath * (Deaths - speedUpFromDeath + 1) : 1f;
    bool PassiveDrain => Deaths >= passiveDrainFromDeath;

    float RoundDuration
    {
        get
        {
            int cuts = Mathf.Clamp(Deaths - timeCutFromDeath + 1, 0, timeCutUntilDeath - timeCutFromDeath + 1);
            return Mathf.Max(5f, duration - timeCutPerDeath * cuts);
        }
    }

    void Awake()
    {
        if (minigameCamera != null) minigameCamera.enabled = false;
        heartRenderer = heart.GetComponent<SpriteRenderer>();
        heartColor = heartRenderer.color;
        UpdateFill();
    }

    public void Begin(Action win, Action lose)
    {
        onWin = win;
        onLose = lose;
        shotsThisRound = 0;
        Deaths++;
        Score = 0;
        roundDuration = RoundDuration;
        TimeLeft = roundDuration;
        spawnTimer = 0.5f;
        fireTimer = 0f;
        drainTimer = 0f;
        passiveDrainTimer = 0f;
        AttachedBacteria = 0;
        heart.position = new Vector3(HeartX, Center.y, heart.position.z);
        heart.rotation = Quaternion.Euler(0f, 0f, 90f);
        UpdateFill();

        if (gameplayCamera != null) gameplayCamera.enabled = false;
        minigameCamera.enabled = true;
        IsRunning = true;
    }

    void Update()
    {
        if (!IsRunning || GamePause.IsPaused) return;

        var kb = Keyboard.current;
        if (kb != null && kb.altKey.isPressed && kb.sKey.wasPressedThisFrame)
        {
            End(false);
            return;
        }

        float dt = Time.deltaTime;
        TimeLeft -= dt;

        MoveHeart(dt);
        Shoot(dt);
        SpawnEnemies(dt);
        UpdateBullets(dt);
        UpdateEnemies(dt);
        UpdateEnemyBullets(dt);
        UpdateDrain(dt);
        UpdatePassiveDrain(dt);
        UpdateFlash(dt);

        if (Score >= scoreToRevive) End(true);
        else if (TimeLeft <= 0f) End(false);
    }

    void MoveHeart(float dt)
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        float input = 0f;
        if (kb.sKey.isPressed) input -= 1f;
        if (kb.wKey.isPressed) input += 1f;

        float speed = heartSpeed * Mathf.Max(0.25f, Mathf.Pow(bacteriaMoveSlow, AttachedBacteria));
        float y = heart.position.y + input * speed * dt;
        y = Mathf.Clamp(y, Center.y - HalfHeight + heartRadius, Center.y + HalfHeight - heartRadius);
        heart.position = new Vector3(HeartX, y, heart.position.z);
    }

    void Shoot(float dt)
    {
        fireTimer -= dt;
        var kb = Keyboard.current;
        if (kb == null || !kb.spaceKey.isPressed || fireTimer > 0f) return;
        fireTimer = fireCooldown * (1f + bacteriaFireSlow * AttachedBacteria);
        shotsThisRound++;

        var bullet = CreateSprite("Bullet", bulletSprite, new Color(1f, 0.95f, 0.6f), bulletRadius * 2f, 20);
        bullet.position = heart.position + Vector3.right * heartRadius;
        bullets.Add(new Bullet { t = bullet, velocity = Vector2.right * bulletSpeed });
        AudioManager.PlaySfx(Sfx.Shoot, 0.6f);
    }

    void SpawnEnemies(float dt)
    {
        spawnTimer -= dt;
        if (spawnTimer > 0f) return;
        float progress = 1f - Mathf.Clamp01(TimeLeft / roundDuration);
        spawnTimer = Mathf.Lerp(spawnIntervalStart, spawnIntervalEnd, progress);

        Kind kind = PickKind();
        float radius, speed;
        int health;
        Color color;
        string name;
        switch (kind)
        {
            case Kind.WhiteCell:
                radius = whiteRadius; health = whiteHealth; color = whiteColor; name = "WhiteBloodCell";
                speed = UnityEngine.Random.Range(whiteSpeedMin, whiteSpeedMax);
                break;
            case Kind.Bacteria:
                radius = bacteriaRadius; health = bacteriaHealth; color = bacteriaColor; name = "Bacteria";
                speed = UnityEngine.Random.Range(bacteriaSpeedMin, bacteriaSpeedMax);
                break;
            default:
                radius = cellRadius; health = 1; color = new Color(0.85f, 0.08f, 0.12f); name = "RedBloodCell";
                speed = UnityEngine.Random.Range(cellSpeedMin, cellSpeedMax) * Mathf.Lerp(1f, 1.5f, progress);
                break;
        }
        speed *= SpeedMultiplier;

        float h = HalfHeight - radius;
        var t = CreateSprite(name, cellSprite, color, radius * 2f, kind == Kind.Bacteria ? 16 : 15);
        t.position = Center + new Vector2(HalfWidth + radius, UnityEngine.Random.Range(-h, h));
        enemies.Add(new Enemy
        {
            kind = kind,
            t = t,
            sr = t.GetComponent<SpriteRenderer>(),
            color = color,
            velocity = Vector2.left * speed,
            speed = speed,
            radius = radius,
            health = health,
            phase = UnityEngine.Random.value * 10f,
            shootTimer = UnityEngine.Random.Range(redShootInterval * 0.4f, redShootInterval),
        });
    }

    Kind PickKind()
    {
        float roll = UnityEngine.Random.value;
        bool bacteria = Deaths >= bacteriaFromDeath;
        bool white = Deaths >= whiteFromDeath;
        if (bacteria && roll < bacteriaChance) return Kind.Bacteria;
        float whiteStart = bacteria ? bacteriaChance : 0f;
        if (white && roll < whiteStart + whiteChance) return Kind.WhiteCell;
        return Kind.RedCell;
    }

    void UpdateBullets(float dt)
    {
        for (int i = bullets.Count - 1; i >= 0; i--)
        {
            var b = bullets[i];
            b.t.position += (Vector3)(b.velocity * dt);

            Vector2 local = (Vector2)b.t.position - Center;
            if (Mathf.Abs(local.x) > HalfWidth + 1f || Mathf.Abs(local.y) > HalfHeight + 1f)
            {
                RemoveBullet(i);
                continue;
            }

            int hit = FindEnemyHit(b.t.position, bulletRadius);
            if (hit < 0) continue;

            RemoveBullet(i);
            var e = enemies[hit];
            e.health--;
            e.flash = 0.1f;
            if (e.health <= 0)
            {
                RemoveEnemy(hit);
                AddScore(killPoints);
                AudioManager.PlaySfx(Sfx.KillCell);
            }
        }
    }

    int FindEnemyHit(Vector2 pos, float radius)
    {
        for (int i = 0; i < enemies.Count; i++)
        {
            var e = enemies[i];
            if (e.attached) continue;
            float r = radius + e.radius;
            if (((Vector2)e.t.position - pos).sqrMagnitude < r * r) return i;
        }
        return -1;
    }

    void UpdateEnemies(float dt)
    {
        Vector2 heartPos = heart.position;
        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            var e = enemies[i];

            if (e.attached)
            {
                float wobble = 1f + Mathf.Sin(Time.time * 12f + e.phase) * 0.08f;
                e.t.position = heartPos + e.attachOffset * wobble;
                e.t.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(e.attachOffset.y, e.attachOffset.x) * Mathf.Rad2Deg);
                continue;
            }

            Vector2 pos = e.t.position;
            Vector2 toHeart = heartPos - pos;
            if (e.kind == Kind.WhiteCell && !e.charging && pos.x <= Center.x)
                e.charging = true;

            if (e.charging)
            {
                e.velocity = toHeart.normalized * whiteChargeSpeed * SpeedMultiplier;
            }
            else
            {
                bool bacteria = e.kind == Kind.Bacteria;
                float maxVy = e.speed * (bacteria ? 1f : 0.6f);
                float targetVy = Mathf.Clamp(toHeart.y * (bacteria ? 2f : 1f), -maxVy, maxVy);
                if (bacteria) targetVy += Mathf.Sin(Time.time * 4f + e.phase) * e.speed * 0.25f;
                float homing = cellHoming * (bacteria ? bacteriaHoming : 1f);
                e.velocity = new Vector2(-e.speed, Mathf.Lerp(e.velocity.y, targetVy, homing * dt));
            }
            e.t.position += (Vector3)(e.velocity * dt);

            if (e.t.position.x < Center.x - HalfWidth - 1f)
            {
                RemoveEnemy(i);
                continue;
            }

            AnimateEnemy(e, dt);
            if (e.kind == Kind.RedCell) TryShoot(e, dt, heartPos);

            float r = heartRadius + e.radius;
            if (toHeart.sqrMagnitude < r * r)
            {
                if (e.kind == Kind.Bacteria)
                {
                    e.attached = true;
                    e.attachOffset = -toHeart.normalized * heartRadius * 0.9f;
                    e.sr.color = e.color;
                    AttachedBacteria++;
                }
                else
                {
                    RemoveEnemy(i);
                    AddScore(-hitPenalty);
                    hitFlash = 0.2f;
                }
            }
        }
    }

    void TryShoot(Enemy e, float dt, Vector2 heartPos)
    {
        e.shootTimer -= dt;
        if (e.shootTimer > 0f) return;
        Vector2 local = (Vector2)e.t.position - Center;
        if (Mathf.Abs(local.x) > HalfWidth || Mathf.Abs(local.y) > HalfHeight) return;
        e.shootTimer = redShootInterval;

        Vector2 dir = (heartPos - (Vector2)e.t.position).normalized;
        var bullet = CreateSprite("EnemyBullet", bulletSprite, redBulletColor, redBulletRadius * 2f, 19);
        bullet.position = (Vector2)e.t.position + dir * e.radius;
        enemyBullets.Add(new Bullet { t = bullet, velocity = dir * redBulletSpeed });
    }

    void UpdateEnemyBullets(float dt)
    {
        float r = heartRadius + redBulletRadius;
        Vector2 heartPos = heart.position;
        for (int i = enemyBullets.Count - 1; i >= 0; i--)
        {
            var b = enemyBullets[i];
            b.t.position += (Vector3)(b.velocity * dt);

            Vector2 local = (Vector2)b.t.position - Center;
            if (Mathf.Abs(local.x) > HalfWidth + 1f || Mathf.Abs(local.y) > HalfHeight + 1f)
            {
                RemoveFrom(enemyBullets, i);
                continue;
            }

            if (((Vector2)b.t.position - heartPos).sqrMagnitude < r * r)
            {
                RemoveFrom(enemyBullets, i);
                AddScore(-redBulletPenalty);
                hitFlash = 0.2f;
            }
        }
    }

    void AnimateEnemy(Enemy e, float dt)
    {
        float d = e.radius * 2f;
        switch (e.kind)
        {
            case Kind.Bacteria:
                float squirm = Mathf.Sin(Time.time * 10f + e.phase) * 0.15f;
                e.t.localScale = new Vector3(d * (1.5f + squirm), d * (0.85f - squirm), 1f);
                e.t.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 3f + e.phase) * 25f);
                break;
            default:
                float pulse = 1f + Mathf.Sin(Time.time * 8f + e.phase) * 0.08f;
                e.t.localScale = new Vector3(d * pulse, d / pulse, 1f);
                break;
        }

        Color baseColor = e.color;
        if (e.kind == Kind.WhiteCell && e.charging)
            baseColor = whiteChargeColor;
        e.flash = Mathf.Max(0f, e.flash - dt);
        e.sr.color = e.flash > 0f ? Color.white : baseColor;
    }

    void UpdateDrain(float dt)
    {
        if (AttachedBacteria < bacteriaDrainCount)
        {
            drainTimer = 0f;
            return;
        }
        drainTimer += dt;
        while (drainTimer >= bacteriaDrainInterval)
        {
            drainTimer -= bacteriaDrainInterval;
            AddScore(-bacteriaDrainAmount);
            hitFlash = 0.15f;
        }
    }

    void UpdatePassiveDrain(float dt)
    {
        if (!PassiveDrain) return;
        passiveDrainTimer += dt;
        while (passiveDrainTimer >= passiveDrainInterval)
        {
            passiveDrainTimer -= passiveDrainInterval;
            if (Score <= 0) continue;
            AddScore(-passiveDrainAmount);
            hitFlash = Mathf.Max(hitFlash, 0.1f);
        }
    }

    void UpdateFlash(float dt)
    {
        hitFlash = Mathf.Max(0f, hitFlash - dt);
        heartRenderer.color = hitFlash > 0f ? Color.white : heartColor;
    }

    void AddScore(int amount)
    {
        Score = Mathf.Clamp(Score + amount, 0, scoreToRevive);
        UpdateFill();
    }

    void UpdateFill()
    {
        float fill = scoreToRevive > 0 ? (float)Score / scoreToRevive : 0f;
        heartFill.localScale = Vector3.one * (heartFillMaxScale * fill);
    }

    void End(bool won)
    {
        IsRunning = false;
        for (int i = enemies.Count - 1; i >= 0; i--) RemoveEnemy(i);
        for (int i = bullets.Count - 1; i >= 0; i--) RemoveBullet(i);
        for (int i = enemyBullets.Count - 1; i >= 0; i--) RemoveFrom(enemyBullets, i);
        AttachedBacteria = 0;

        minigameCamera.enabled = false;
        if (gameplayCamera != null) gameplayCamera.enabled = true;

        if (won)
        {
            silentLossStreak = 0;
            onWin?.Invoke();
            return;
        }

        silentLossStreak = shotsThisRound == 0 ? silentLossStreak + 1 : 0;
        if (silentLossStreak >= silentLossesToTear)
        {
            silentLossStreak = 0;
            TornApartSequence.Armed = true;
        }
        onLose?.Invoke();
    }

    Transform CreateSprite(string name, Sprite sprite, Color color, float size, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, true);
        go.transform.localScale = new Vector3(size, size, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = order;
        return go.transform;
    }

    void RemoveEnemy(int index)
    {
        Destroy(enemies[index].t.gameObject);
        enemies.RemoveAt(index);
    }

    void RemoveBullet(int index) => RemoveFrom(bullets, index);

    static void RemoveFrom(List<Bullet> list, int index)
    {
        Destroy(list[index].t.gameObject);
        list.RemoveAt(index);
    }

    void OnGUI()
    {
        if (!IsRunning || GamePause.IsPaused) return;
        var style = new GUIStyle(GUI.skin.label) { fontSize = 28, alignment = TextAnchor.UpperCenter, fontStyle = FontStyle.Bold };
        var small = new GUIStyle(style) { fontSize = 16, fontStyle = FontStyle.Normal };
        GUI.Label(new Rect(0, 10, Screen.width, 40), $"¡REVIVE!   Tiempo: {Mathf.CeilToInt(TimeLeft)}   Corazón: {Score}/{scoreToRevive}", style);
        GUI.Label(new Rect(0, 48, Screen.width, 30), $"W/S: mover · Espacio: disparar · Alt+S: rendirse · Matar +{killPoints} · Te tocan -{hitPenalty}", small);

        string info = $"Muerte nº {Deaths}";
        if (roundDuration < duration) info += $" · {roundDuration:0}s";
        if (PassiveDrain) info += $" · -{passiveDrainAmount} cada {passiveDrainInterval:0}s";
        if (SpeedMultiplier > 1f) info += $" · Bichos x{SpeedMultiplier:0.00}";
        if (AttachedBacteria > 0)
        {
            info += $" · Bacterias pegadas: {AttachedBacteria}";
            if (AttachedBacteria >= bacteriaDrainCount) info += $" (¡-{bacteriaDrainAmount} cada {bacteriaDrainInterval:0}s!)";
        }
        GUI.color = AttachedBacteria >= bacteriaDrainCount ? new Color(0.6f, 1f, 0.4f) : Color.white;
        GUI.Label(new Rect(0, 72, Screen.width, 30), info, small);
        GUI.color = Color.white;
    }
}
