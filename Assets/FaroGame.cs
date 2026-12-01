using System.Collections.Generic;
using UnityEngine;

public sealed partial class FaroGame : MonoBehaviour
{
    private enum Phase { Menu, Playing, Paused, Lost, Won }

    private sealed class Storm
    {
        public Vector2 Position;
        public Transform View;
        public float WakeAt;
    }

    private const int Target = 8;
    private const float MaxCharge = 32f;
    private static readonly Vector2 HalfField = new(8.5f, 3.75f);
    private static readonly Vector2 Beacon = new(0, -0.3f);
    private static readonly Vector2[] BatterySpots =
    {
        new(-6.7f, 2.6f), new(6.6f, 2.5f), new(5.8f, -2.8f), new(-5.9f, -2.6f),
        new(-3.5f, 1.35f), new(3.4f, 1.5f), new(2.6f, -2.65f), new(-2.8f, -2.65f),
        new(-7.3f, 0.25f), new(7.25f, 0.1f), new(0, 2.7f), new(0, -3.2f)
    };
    private static readonly Vector2[] StormEntries =
    {
        new(-7.9f, -3.3f), new(7.8f, 3.15f), new(-7.8f, 3.05f), new(7.75f, -3.3f)
    };

    private readonly List<Transform> batteries = new();
    private readonly List<Storm> storms = new();
    private readonly int[] batteryOrder = new int[BatterySpots.Length];
    private readonly System.Random random = new();
    private Phase phase;
    private Transform sceneArt;
    private Transform player;
    private Transform lamp;
    private Sprite batterySprite;
    private Sprite stormSprite;
    private Vector2 position;
    private Vector2 facing = Vector2.right;
    private Vector2 boostDirection;
    private int delivered;
    private int carrying;
    private int nextBattery;
    private float charge;
    private float elapsed;
    private float dash;
    private float cooldown;
    private float shield;
    private float noticeEnds;
    private string notice;

    private void Awake()
    {
        SetUpArt();
        charge = MaxCharge;
        player.position = new Vector3(0, -1.5f);
    }

    private void Update()
    {
        FitCamera();
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (phase == Phase.Playing) phase = Phase.Paused;
            else if (phase == Phase.Paused) phase = Phase.Playing;
            return;
        }

        if (phase != Phase.Playing)
        {
            if (Input.GetKeyDown(KeyCode.Return))
            {
                if (phase == Phase.Paused) phase = Phase.Playing;
                else BeginRun();
            }
            return;
        }

        float dt = Time.deltaTime;
        elapsed += dt;
        charge = Mathf.Max(0, charge - dt);
        if (charge <= 0)
        {
            ShowResult(Phase.Lost);
            return;
        }

        MovePlayer(dt);
        CollectBatteries();
        DeliverBatteries();
        if (phase != Phase.Playing) return;

        MoveStorms(dt);
        if (charge <= 0) ShowResult(Phase.Lost);

        player.position = new Vector3(position.x, position.y + Mathf.Sin(elapsed * 10) * 0.045f);
        player.localScale = new Vector3(facing.x < 0 ? -1 : 1, 1, 1);
        player.GetChild(0).GetComponent<SpriteRenderer>().color =
            shield > 0 && Mathf.FloorToInt(shield * 14) % 2 == 0 ? new Color(1, 1, 1, 0.35f) : Color.white;
        lamp.localScale = Vector3.one * (0.87f + 0.13f * Mathf.Sin(elapsed * (charge < 8 ? 15 : 4)));
    }

    private void BeginRun()
    {
        foreach (Transform battery in batteries) Destroy(battery.gameObject);
        foreach (Storm storm in storms) Destroy(storm.View.gameObject);
        batteries.Clear();
        storms.Clear();

        elapsed = 0;
        delivered = 0;
        carrying = 0;
        nextBattery = 0;
        dash = cooldown = shield = 0;
        charge = MaxCharge;
        position = new Vector2(0, -1.5f);
        player.position = position;
        facing = Vector2.right;
        phase = Phase.Playing;
        for (int i = 0; i < batteryOrder.Length; i++) batteryOrder[i] = i;
        for (int i = batteryOrder.Length - 1; i > 0; i--)
        {
            int other = random.Next(i + 1);
            (batteryOrder[i], batteryOrder[other]) = (batteryOrder[other], batteryOrder[i]);
        }
        for (int i = 0; i < 4; i++) SpawnBattery();
        SpawnStorm();
        Notify("Recoge baterías y vuelve al faro", 3f);
    }

    private void MovePlayer(float dt)
    {
        Vector2 input = new(
            (Held(KeyCode.D, KeyCode.RightArrow) ? 1 : 0) - (Held(KeyCode.A, KeyCode.LeftArrow) ? 1 : 0),
            (Held(KeyCode.W, KeyCode.UpArrow) ? 1 : 0) - (Held(KeyCode.S, KeyCode.DownArrow) ? 1 : 0));
        if (input.sqrMagnitude > 0) facing = input.normalized;
        cooldown = Mathf.Max(0, cooldown - dt);
        shield = Mathf.Max(0, shield - dt);
        if (cooldown <= 0 && Input.GetKeyDown(KeyCode.Space))
        {
            dash = 0.19f;
            cooldown = 1.2f;
            boostDirection = facing;
            PlaySound(510, 0.12f, -200);
        }

        float boostedTime = Mathf.Min(dash, dt);
        position += boostDirection * (12 * boostedTime) + input.normalized * (4.25f * (dt - boostedTime));
        dash -= boostedTime;
        position = new Vector2(Mathf.Clamp(position.x, -HalfField.x, HalfField.x),
            Mathf.Clamp(position.y, -HalfField.y, HalfField.y));
    }

    private static bool Held(KeyCode first, KeyCode second) => Input.GetKey(first) || Input.GetKey(second);

    private void CollectBatteries()
    {
        for (int i = batteries.Count - 1; i >= 0 && carrying < 2; i--)
        {
            Transform battery = batteries[i];
            if (Vector2.Distance(position, battery.position) >= 0.52f) continue;
            batteries.RemoveAt(i);
            Destroy(battery.gameObject);
            carrying++;
            PlaySound(650 + 140 * carrying, 0.13f, 280);
            Notify(carrying == 2 ? "Mochila llena. ¡Al faro!" : "Batería recogida", 1.55f);
        }
    }

    private void DeliverBatteries()
    {
        if (carrying == 0 || Vector2.Distance(position, Beacon) > 1.05f) return;
        int deliveredNow = carrying;
        delivered += carrying;
        charge = Mathf.Min(MaxCharge, charge + 9f * carrying);
        carrying = 0;
        if (delivered >= Target)
        {
            ShowResult(Phase.Won);
            return;
        }

        for (int i = 0; i < deliveredNow; i++) SpawnBattery();
        int desiredStorms = 1 + delivered / 2;
        while (storms.Count < desiredStorms) SpawnStorm();
        PlaySound(440, 0.34f, 530);
        Notify(deliveredNow == 2 ? "¡Entrega doble! +18 s" : "Faro recargado. +9 s", 1.65f);
    }

    private void MoveStorms(float dt)
    {
        for (int i = 0; i < storms.Count; i++)
        {
            Storm storm = storms[i];
            if (elapsed < storm.WakeAt)
            {
                storm.View.localScale = Vector3.one * (0.35f + 0.65f * Mathf.Abs(Mathf.Sin(elapsed * 13)));
                continue;
            }

            Vector2 pursuit = (position - storm.Position).normalized;
            Vector2 drift = new(-pursuit.y, pursuit.x);
            storm.Position += (pursuit + drift * (0.26f * Mathf.Sin(elapsed * 3.2f + i * 1.7f)))
                * ((1.48f + i * 0.12f + delivered * 0.085f) * dt);
            storm.View.position = storm.Position;
            storm.View.localScale = Vector3.one;
            storm.View.Rotate(0, 0, (110 + i * 18) * dt);
            if (shield > 0 || dash > 0 || Vector2.Distance(position, storm.Position) > 0.65f) continue;

            shield = 1.25f;
            charge = Mathf.Max(0, charge - 6);
            Vector2 away = (position - storm.Position).normalized;
            position += (away == Vector2.zero ? Vector2.up : away) * 0.7f;
            PlaySound(155, 0.26f, -80);
            Notify("¡Remolino! −6 s", 1.4f);
        }
    }

    private void SpawnBattery()
    {
        if (nextBattery >= batteryOrder.Length) return;
        Vector2 spot = BatterySpots[batteryOrder[nextBattery++]];
        batteries.Add(Place("Batería", batterySprite, spot, new Vector2(0.51f, 0.62f), Color.white, 4));
    }

    private void SpawnStorm()
    {
        Vector2 entry = StormEntries[storms.Count];
        Transform view = Place("Remolino", stormSprite, entry, Vector2.one * 1.22f, Color.white, 6);
        Transform visual = view.GetChild(0);
        storms.Add(new Storm { Position = entry, View = view, WakeAt = elapsed + 1.05f });
        visual.GetComponent<SpriteRenderer>().color = new Color(1, 1, 1, 0.94f);
    }

    private void Notify(string message, float duration)
    {
        notice = message;
        noticeEnds = elapsed + duration;
    }

    private void ShowResult(Phase result)
    {
        phase = result;
        PlaySound(result == Phase.Won ? 520 : 240, 0.7f, result == Phase.Won ? 440 : -140);
    }
}
