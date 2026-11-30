using UnityEngine;
using UnityEngine.Rendering;

public sealed class PlayerVisualFeedback
{
    private const float PowerUpFadeDuration = 0.12f;
    private const float InvincibilityWarningDuration = 2f;
    private const float BlinkFrequency = 5f;
    private const float MinimumOpacity = 0.55f;
    private const float OpacityRecoveryDuration = 0.25f;

    private readonly Material material;
    private readonly PlayerController player;
    private readonly Color normalColor;
    private readonly Color lifeColor;
    private readonly Color invincibilityColor;
    private readonly Color fireballColor;
    private readonly Color deathColor;
    private readonly float flashInDuration;
    private readonly float flashOutDuration;

    private static readonly string[] BlendProperties =
    {
        "_Surface", "_Blend", "_SrcBlend", "_DstBlend",
        "_SrcBlendAlpha", "_DstBlendAlpha", "_ZWrite", "_BlendModePreserveSpecular"
    };
    private readonly float[] originalBlendValues;
    private readonly int originalRenderQueue;
    private readonly string originalRenderType;
    private readonly bool originalDepthPass;
    private bool transparent;

    private Color baseColor;
    private Color transitionFrom;
    private Color transitionTarget;
    private float transitionElapsed;
    private Color flashFrom;
    private Color flashColor;
    private float flashElapsed;
    private bool flashing;
    private bool deathFlash;
    private float previousShieldTime;

    public PlayerVisualFeedback(
        Material material, PlayerController player,
        Color lifeColor, Color invincibilityColor, Color fireballColor,
        Color deathColor, float flashInDuration, float flashOutDuration)
    {
        this.material = material;
        this.player = player;
        normalColor = material.color;
        this.lifeColor = lifeColor;
        this.invincibilityColor = invincibilityColor;
        this.fireballColor = fireballColor;
        this.deathColor = deathColor;
        this.flashInDuration = flashInDuration;
        this.flashOutDuration = flashOutDuration;

        originalBlendValues = new float[BlendProperties.Length];
        for (int i = 0; i < BlendProperties.Length; i++)
        {
            originalBlendValues[i] = material.GetFloat(BlendProperties[i]);
        }
        originalRenderQueue = material.renderQueue;
        originalRenderType = material.GetTag("RenderType", false);
        originalDepthPass = material.GetShaderPassEnabled("DepthOnly");

        Reset();
        player.PowerUpCollected += OnPowerUpCollected;
    }

    public void Tick(float deltaTime)
    {
        if (deathFlash || player.Health <= 0) return;

        float shieldTime = player.ShieldProtectionTimeRemaining;
        if (shieldTime > 0f && previousShieldTime <= 0f)
        {
            baseColor = transitionFrom = transitionTarget = normalColor;
            flashing = false;
        }
        previousShieldTime = shieldTime;

        Color underlyingColor = player.HasFireballPowerup ? fireballColor : normalColor;
        Color target = player.InvincibilityTimeRemaining > 0f
            ? invincibilityColor
            : (shieldTime > 0f ? normalColor : underlyingColor);

        FadeTo(target, deltaTime);
        Color displayedColor = baseColor;

        float invincibilityTime = player.InvincibilityTimeRemaining;
        if (invincibilityTime > 0f && invincibilityTime <= InvincibilityWarningDuration)
        {
            float elapsed = InvincibilityWarningDuration - invincibilityTime;
            float yellowAmount = 0.5f + 0.5f * Mathf.Cos(elapsed * BlinkFrequency * 2f * Mathf.PI);
            displayedColor = Color.Lerp(underlyingColor, baseColor, yellowAmount);
        }

        if (flashing)
        {
            displayedColor = AdvanceFlash(deltaTime, displayedColor);
        }

        float opacity = 1f;
        if (shieldTime > 0f && invincibilityTime <= 0f)
        {
            float elapsed = PlayerController.FireballShieldDuration - shieldTime;
            float recoveryStart = PlayerController.FireballShieldDuration - OpacityRecoveryDuration;
            if (elapsed < recoveryStart)
            {
                opacity = GetBlinkOpacity(elapsed);
            }
            else
            {
                float progress = Interpolate.GetLerpTime(
                    elapsed - recoveryStart, OpacityRecoveryDuration);
                opacity = Interpolate.Lerp(
                    GetBlinkOpacity(recoveryStart), 1f, Ease.OutCubic(progress));
            }
        }

        ApplyColor(displayedColor, opacity);
    }

    public void TickDeathFlash(float deltaTime)
    {
        if (!deathFlash)
        {
            deathFlash = true;
            Flash(deathColor);
        }

        ApplyColor(AdvanceFlash(deltaTime, normalColor), 1f);
    }

    public void Reset()
    {
        baseColor = transitionFrom = transitionTarget = normalColor;
        transitionElapsed = 0f;
        flashing = false;
        deathFlash = false;
        previousShieldTime = 0f;
        ApplyColor(normalColor, 1f);
    }

    public void Cleanup()
    {
        player.PowerUpCollected -= OnPowerUpCollected;
    }

    private void OnPowerUpCollected(PowerUpType type)
    {
        if (type == PowerUpType.ExtraLife)
        {
            Flash(lifeColor);
        }
    }

    private void FadeTo(Color target, float deltaTime)
    {
        target.a = normalColor.a;
        if (target != transitionTarget)
        {
            transitionFrom = baseColor;
            transitionTarget = target;
            transitionElapsed = 0f;
        }

        transitionElapsed += deltaTime;
        float progress = Interpolate.GetLerpTime(transitionElapsed, PowerUpFadeDuration);
        baseColor = Color.Lerp(transitionFrom, transitionTarget, Ease.OutCubic(progress));
    }

    private void Flash(Color color)
    {
        flashFrom = material.color;
        flashColor = color;
        flashElapsed = 0f;
        flashing = true;
    }

    private Color AdvanceFlash(float deltaTime, Color returnColor)
    {
        flashElapsed += deltaTime;
        if (flashElapsed < flashInDuration)
        {
            float progress = Interpolate.GetLerpTime(flashElapsed, flashInDuration);
            return Color.Lerp(flashFrom, flashColor, Ease.OutCubic(progress));
        }

        float recovery = Interpolate.GetLerpTime(
            flashElapsed - flashInDuration, flashOutDuration);
        flashing = recovery < 1f;
        return Color.Lerp(flashColor, returnColor, Ease.OutCubic(recovery));
    }

    private static float GetBlinkOpacity(float elapsed)
    {
        float progress = 0.5f - 0.5f * Mathf.Cos(elapsed * BlinkFrequency * 2f * Mathf.PI);
        return Mathf.Lerp(1f, MinimumOpacity, progress);
    }

    private void ApplyColor(Color color, float opacity)
    {
        SetTransparent(opacity < 1f);
        color.a = normalColor.a * opacity;
        material.color = color;
    }

    private void SetTransparent(bool value)
    {
        if (transparent == value) return;
        transparent = value;

        if (value)
        {
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_BlendModePreserveSpecular", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetShaderPassEnabled("DepthOnly", false);
            material.renderQueue = (int)RenderQueue.Transparent;
        }
        else
        {
            for (int i = 0; i < BlendProperties.Length; i++)
            {
                material.SetFloat(BlendProperties[i], originalBlendValues[i]);
            }
            material.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", originalRenderType);
            material.SetShaderPassEnabled("DepthOnly", originalDepthPass);
            material.renderQueue = originalRenderQueue;
        }
    }
}
