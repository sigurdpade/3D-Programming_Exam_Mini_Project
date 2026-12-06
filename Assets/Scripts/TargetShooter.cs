using System.Collections.Generic;
using Fragsurf.Movement;
using UnityEngine;
using VolumetricLines;

// Resolves shots after ShoulderCamera moves, then draws the HUD for that camera.
[DefaultExecutionOrder(10)]
[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public sealed class TargetShooter : MonoBehaviour
{
    [SerializeField] private Transform muzzle;
    [SerializeField] private VolumetricLineBehavior laserPrefab;
    [SerializeField, Min(0.01f)] private float laserDuration = 0.5f;
    [SerializeField, Min(1f)] private float laserMissDistance = 80f;

    [SerializeField] private AudioSource reloadSound;
    [SerializeField] private AudioSource successfulShotSound;
    [SerializeField] private AudioSource failedShotSound;

    [SerializeField, Min(0.01f), Tooltip("Seconds between shots at zero movement speed.")]
    private float stationaryCooldown = 3f;
    [SerializeField, Min(0.01f), Tooltip("Seconds between shots at or above Speed For Minimum Cooldown.")]
    private float minimumCooldown = 0.5f;
    [SerializeField, Min(0.01f), Tooltip("Movement speed in units per second at which the shortest cooldown is reached.")]
    private float speedForMinimumCooldown = 100f;

    private const int MaxHitStreak = 5;
    private const int PointsPerSpeedUnit = 100;
    private const float PointsPopupDuration = 1.15f;

    private Camera aimCamera;
    private SurfCharacter player;
    private int shotLayers;
    private float nextShotTime;
    private float lastShotCooldown;
    private int score;
    private int hitStreak;
    private VolumetricLineBehavior laser;
    private MeshRenderer laserRenderer;
    private float hideLaserAt;
    private readonly List<PointsPopup> pointsPopups = new List<PointsPopup>();
    private GUIStyle pointsPopupStyle;
    private GUIStyle hudStyle;

    // Use the movement controller's velocity directly, so the score does not multiply speed by the air-zoom time scale.
    private float PlayerSpeed => player != null ? player.moveData.velocity.magnitude : 0f;
    private float ScoreMultiplier => hitStreak * (player != null ? player.TrickShotMultiplier : 1f);

    private void Awake()
    {
        aimCamera = GetComponent<Camera>();
        player = GetComponentInParent<SurfCharacter>();
        // Ignore the glass panels so targets below the platform can be hit through it.
        shotLayers = Physics.DefaultRaycastLayers & ~LayerMask.GetMask("Glass Floor");

        // Reuse one violet laser renderer for every shot. LineWidth sets its thickness.
        if (laserPrefab != null)
        {
            laser = Instantiate(laserPrefab, Vector3.zero, Quaternion.identity);
            laser.name = "Shot Laser";
            laserRenderer = laser.GetComponent<MeshRenderer>();
            laserRenderer.enabled = false;
            laser.LineColor = new Color(0.67f, 0.25f, 1f);
            laser.LineWidth = 0.2f;
            laser.LightSaberFactor = 1f;
        }
    }

    private void LateUpdate()
    {
        if (Input.GetKeyDown(KeyCode.R))
            GameAudio.ToggleMute();

        // Expire point popups in real time so their fade stays readable during slow motion.
        while (pointsPopups.Count > 0 && Time.unscaledTime - pointsPopups[0].StartedAt >= PointsPopupDuration)
            pointsPopups.RemoveAt(0);

        if (laserRenderer != null && laserRenderer.enabled && Time.time >= hideLaserAt)
            laserRenderer.enabled = false;

        if (Time.timeScale <= 0f || Time.time < nextShotTime || !Input.GetMouseButtonDown(0))
            return;

        // Set the cooldown using speed at the moment of firing. Mathf.Lerp clamps the blend at the configured speed threshold.
        float speed = PlayerSpeed;
        lastShotCooldown = Mathf.Lerp(stationaryCooldown, Mathf.Min(stationaryCooldown, minimumCooldown),
            speed / speedForMinimumCooldown);
        nextShotTime = Time.time + lastShotCooldown;

        // Aim from the crosshair, then resolve the actual shot and visual beam from the muzzle.
        Ray aimRay = aimCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        Ray ray = GetShotRay(aimRay);
        bool hitSomething = Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, shotLayers,
            QueryTriggerInteraction.Ignore);
        ShowLaser(ray.origin, hitSomething ? hit.point : ray.GetPoint(laserMissDistance));

        if (hitSomething && hit.collider.TryGetComponent(out DroneTarget target))
        {
            target.Hit();
            AwardHitPoints(speed);
         successfulShotSound?.Play();
        }
        else
        {
            hitStreak = 0;
            failedShotSound?.Play();
        }
    }

    private void AwardHitPoints(float speed)
    {
        // Count this hit in the streak before awarding speed × streak × trick multiplier × 100.
        hitStreak = Mathf.Min(hitStreak + 1, MaxHitStreak);
        int earnedPoints = Mathf.RoundToInt(speed * ScoreMultiplier * PointsPerSpeedUnit);
        score += earnedPoints;
        pointsPopups.Add(new PointsPopup($"+{earnedPoints:N0}", Time.unscaledTime));
    }

    private void ShowLaser(Vector3 start, Vector3 end)
    {
        if (laser == null || (end - start).sqrMagnitude < 0.0001f)
            return;

        laser.transform.position = start;
        // The line takes local endpoints, so its end is the offset from the world-space muzzle position.
        laser.SetStartAndEndPoints(Vector3.zero, end - start);
        laserRenderer.enabled = true;
        hideLaserAt = Time.time + laserDuration;
    }

    private void OnDestroy()
    {
        if (laser != null)
            Destroy(laser.gameObject);
    }

    private Ray GetShotRay(Ray aimRay)
    {
        if (muzzle == null)
            return aimRay;

        // Converge on the crosshair's hit point when it is forward of the muzzle. Otherwise fire parallel to the camera ray.
        if (Physics.Raycast(aimRay, out RaycastHit aimHit, Mathf.Infinity, shotLayers, QueryTriggerInteraction.Ignore))
        {
            Vector3 direction = aimHit.point - muzzle.position;
            if (Vector3.Dot(direction, aimRay.direction) > 0f)
                return new Ray(muzzle.position, direction.normalized);
        }

        return new Ray(muzzle.position, aimRay.direction);
    }

    private void OnGUI()
    {
        if (!aimCamera.isActiveAndEnabled || Event.current.type != EventType.Repaint)
            return;

        // Use the active camera viewport for HUD placement. GUI coordinates put the origin at the top left.
        Rect viewport = aimCamera.pixelRect;
        float scale = Mathf.Clamp(viewport.height / 900f, 0.7f, 1.5f);
        DrawCornerStats(viewport, scale);
        Vector2 center = viewport.center;
        center.y = Screen.height - center.y;
        DrawCooldown(center, scale);
        DrawStamina(viewport, scale);
        DrawPointsPopups(viewport, scale);

        GUI.DrawTexture(new Rect(center.x - 3f, center.y - 3f, 6f, 6f),
            Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, Color.black, 0f, 3f);
        GUI.DrawTexture(new Rect(center.x - 2f, center.y - 2f, 4f, 4f),
            Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, Color.white, 0f, 2f);
    }

    private void DrawCornerStats(Rect viewport, float scale)
    {
        float margin = 24f * scale;
        float bottom = Screen.height - viewport.yMin - margin;
        float left = viewport.xMin + margin;
        float right = viewport.xMax - margin;
        float width = Mathf.Min(270f * scale, (viewport.width - 3f * margin) * 0.5f);
        var velocity = new Rect(left, bottom - 42f * scale, width, 42f * scale);
        var total = new Rect(right - width, bottom - 48f * scale, width, 48f * scale);
        Color accent = new Color(0.85f, 0.76f, 1f);

        DrawHudText(total, score.ToString("N0"), 38f * scale, TextAnchor.LowerRight, Color.white);
        DrawHudText(new Rect(total.x, total.y - 22f * scale, width, 23f * scale),
            $"x{ScoreMultiplier:0.###}", 22f * scale, TextAnchor.LowerRight, accent);
        DrawHudText(velocity, $"{PlayerSpeed:0.0} u/s", 28f * scale, TextAnchor.LowerLeft, Color.white);
        DrawHudText(new Rect(left, velocity.y - 9f * scale, width, 20f * scale),
            "Velocity", 14f * scale, TextAnchor.LowerLeft, accent);

        if (GameAudio.IsMuted)
        {
            DrawHudText(new Rect(left, velocity.y - 32f * scale, width, 20f * scale),
                "Audio muted [R]", 13f * scale, TextAnchor.LowerLeft, accent);
        }
    }

    private void DrawHudText(Rect bounds, string value, float size, TextAnchor alignment, Color color)
    {
        hudStyle ??= new GUIStyle(GUI.skin.label)
        {
            fontStyle = FontStyle.Bold,
            padding = new RectOffset()
        };
        hudStyle.fontSize = Mathf.RoundToInt(size);
        hudStyle.alignment = alignment;

        Color previousColor = GUI.color;
        GUI.color = new Color(0.06f, 0.03f, 0.10f, 0.95f);
        var shadow = new Rect(bounds.x + 1f, bounds.y + 2f, bounds.width, bounds.height);
        GUI.Label(shadow, value, hudStyle);
        GUI.color = color;
        GUI.Label(bounds, value, hudStyle);
        GUI.color = previousColor;
    }

    private void DrawPointsPopups(Rect viewport, float scale)
    {
        if (player == null || pointsPopups.Count == 0)
            return;

        // Project a point to the player's right and stack recent scores as they rise and fade.
        Vector3 anchor = player.transform.position + Vector3.up * 0.42f + aimCamera.transform.right * 0.64f;
        Vector3 screenPoint = aimCamera.WorldToScreenPoint(anchor);
        if (screenPoint.z <= aimCamera.nearClipPlane || !viewport.Contains((Vector2)screenPoint))
            return;

        pointsPopupStyle ??= new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontStyle = FontStyle.Bold,
            clipping = TextClipping.Overflow
        };
        pointsPopupStyle.fontSize = Mathf.RoundToInt(21f * scale);

        Color previousColor = GUI.color;
        for (int i = 0; i < pointsPopups.Count; i++)
        {
            PointsPopup popup = pointsPopups[i];
            float age = Mathf.Clamp01((Time.unscaledTime - popup.StartedAt) / PointsPopupDuration);
            float alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 1f, age));
            float rise = 29f * age + 17f * (pointsPopups.Count - 1 - i);
            float y = Screen.height - screenPoint.y - rise * scale;
            var label = new Rect(screenPoint.x + 5f * scale, y, viewport.xMax - screenPoint.x, 25f * scale);

            GUI.color = new Color(0.09f, 0.05f, 0.13f, alpha * 0.92f);
            GUI.Label(new Rect(label.x + scale, label.y + 2f * scale, label.width, label.height), popup.Text, pointsPopupStyle);
            GUI.color = new Color(1f, 0.89f, 0.54f, alpha);
            GUI.Label(label, popup.Text, pointsPopupStyle);
        }

        GUI.color = previousColor;
    }

    private void DrawCooldown(Vector2 center, float scale)
    {
        // Show the fraction of the current cooldown that has elapsed. A full bar means the next shot is ready.
        float fill = lastShotCooldown > 0f
            ? Mathf.Clamp01(1f - (nextShotTime - Time.time) / lastShotCooldown)
            : 1f;
        var track = new Rect(center.x - 64f * scale, center.y + 32f * scale, 128f * scale, 8f * scale);
        DrawBar(track, new Color(0.06f, 0.04f, 0.11f, 0.72f), 3f * scale);
        if (fill > 0f)
        {
            var progress = new Rect(track.x + scale, track.y + scale, (track.width - 2f * scale) * fill, track.height - 2f * scale);
            DrawBar(progress, new Color(0.91f, 0.84f, 1f, 0.95f), 2f * scale);
        }
    }

    private void DrawStamina(Rect viewport, float scale)
    {
        if (player == null)
            return;

        // Anchor the stamina segments to the player's left and fill one per available point.
        Vector3 anchor = player.transform.position + Vector3.up * 0.2f - aimCamera.transform.right * 0.48f;
        Vector3 screenPoint = aimCamera.WorldToScreenPoint(anchor);
        if (screenPoint.z <= aimCamera.nearClipPlane || !viewport.Contains((Vector2)screenPoint))
            return;

        float segmentWidth = 12f * scale;
        float step = 15f * scale;
        float rightEdge = screenPoint.x - 6f * scale;
        float leftEdge = rightEdge - segmentWidth - (SurfController.MaxStamina - 1) * step;
        float y = Screen.height - screenPoint.y;
        if (leftEdge < viewport.xMin || screenPoint.y - 5f * scale < viewport.yMin)
            return;

        Color charged = new Color(0.72f, 0.94f, 1f, 0.72f);
        Color empty = new Color(0.10f, 0.15f, 0.22f, 0.42f);
        for (int i = 0; i < SurfController.MaxStamina; i++)
        {
            var segment = new Rect(leftEdge + i * step, y, segmentWidth, 5f * scale);
            DrawBar(segment, new Color(0.05f, 0.10f, 0.16f, 0.55f), 1.5f * scale);
            var interior = new Rect(segment.x + scale, segment.y + scale, segment.width - 2f * scale, segment.height - 2f * scale);
            DrawBar(interior, i < player.Stamina ? charged : empty, scale);
        }
    }

    private static void DrawBar(Rect bounds, Color color, float radius)
    {
        GUI.DrawTexture(bounds, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, radius);
    }

    private readonly struct PointsPopup
    {
        public readonly string Text;
        public readonly float StartedAt;

        public PointsPopup(string text, float startedAt)
        {
            Text = text;
            StartedAt = startedAt;
        }
    }
}
