using DG.Tweening;
using UnityEngine;

namespace PlanetDefender
{
    // The defended planet: a real surface map spun on a lit sphere (PD/Planet), Saturn's ring split into a back
    // and a front half, a soft atmosphere halo, the shield bubble and the defence satellite that orbits the planet
    // on the aim direction and carries the weapon.
    public sealed class PlanetView : MonoBehaviour
    {
        // PD/Planet draws the sphere inside 80% of its quad; the outer band is the atmosphere rim.
        public const float SphereFill = 0.8f;
        static readonly int MainTex = Shader.PropertyToID("_SurfaceMap"), Atmo = Shader.PropertyToID("_AtmoColor"),
            Spin = Shader.PropertyToID("_Spin"), Flash = Shader.PropertyToID("_Flash"), Lod = Shader.PropertyToID("_Lod"),
            FlashColor = Shader.PropertyToID("_FlashColor"), RingFront = Shader.PropertyToID("_Front"), DamageId = Shader.PropertyToID("_Damage");
        // Where the wounds open on the surface, in degrees, in the order they appear.
        static readonly float[] BurnAngles = { 38f, 196f, 292f };

        // Satellite layout in rig units (the rig is scaled by SatScale). The sprites are 256 px per unit.
        const float SatScale = 1.15f, OrbitGap = 0.42f, BarrelY = 0.375f, BarrelTipY = 0.59f, CoreY = -0.0234f;
        // Menu orbit: a tilted ellipse that passes in front of the planet and behind it, clear of the menu's labels.
        const float IdleOrbitSpeed = 0.55f, IdleTilt = -14f, IdleScale = 0.62f;
        const int BehindOrderShift = -20;
        static readonly Color HeatTint = new Color(1f, 0.55f, 0.32f);

        Transform pivot, sat, rig;
        // Research lab modules (ApplyResearch): each branch adds a visible part to the satellite or the planet's orbit.
        readonly SpriteRenderer[] armor = new SpriteRenderer[4], brakes = new SpriteRenderer[2], escorts = new SpriteRenderer[3];
        SpriteRenderer thruster, magnetRing, scanRing, scanSweep;
        Transform scanPivot;
        int labHull, labMagnet, labCannon, labReactor, labScanner, labSalvage, labKey = -1;
        static readonly Color ArmorDark = Palette.Hex(0x6F86B4), ArmorLight = Palette.Hex(0xC9D8F2), Flame = new Color(1f, 0.62f, 0.25f);
        // Escort drones (salvage research) circle the planet; the title screen's close-up hides them.
        public bool Escort { get; set; } = true;
        SpriteRenderer body, halo, ringBack, ringFront, shield, core, lens, satBody;
        Color coreColor = Palette.Plasma;
        readonly Transform[] barrels = new Transform[2];
        readonly SpriteRenderer[] barrelSprites = new SpriteRenderer[2], heatGlows = new SpriteRenderer[2];
        Material bodyMaterial;
        GameAssets assets;
        readonly ParticleSystem[] burns = new ParticleSystem[3];
        float damage, damageShown;
        Tween flashTween, shieldTween;
        float radius, orbit;
        float satAngle, satTarget, heat, heatCap, coreKick, coreSize = CoreBase, laserReady = -1f;
        const float CoreBase = 0.34f;
        int barrelCount = 1, loadoutKey = -1;
        bool firing, laserOn, idle, behind;
        float idlePhase = 3.9f;
        readonly System.Collections.Generic.List<SpriteRenderer> satParts = new System.Collections.Generic.List<SpriteRenderer>();
        readonly System.Collections.Generic.List<int> satOrders = new System.Collections.Generic.List<int>();
        // Menu: the satellite circles the planet on its own instead of following an aim.
        public bool Idle
        {
            get => idle;
            set { idle = value; if (!value) DockSatellite(); }
        }
        public PlanetConfig Config { get; private set; }
        public float Radius => radius;

        public static PlanetView Create(GameAssets assets, Transform parent)
        {
            var go = new GameObject("Planet");
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<PlanetView>();
            view.Build(assets);
            return view;
        }

        void Build(GameAssets assets)
        {
            this.assets = assets;
            pivot = new GameObject("Pivot").transform;
            pivot.SetParent(transform, false);
            halo = Sprite(pivot, "Halo", assets.softCircle, assets.glow, -3);
            ringBack = Sprite(pivot, "RingBack", assets.quad, assets.planetRing, -2);
            bodyMaterial = new Material(assets.planet);
            body = Sprite(pivot, "Body", assets.quad, bodyMaterial, 0);
            ringFront = Sprite(pivot, "RingFront", assets.quad, new Material(assets.planetRing), 1);
            ringBack.sharedMaterial = new Material(assets.planetRing);
            ringBack.sharedMaterial.SetFloat(RingFront, 0f);
            ringFront.sharedMaterial.SetFloat(RingFront, 1f);
            shield = Sprite(pivot, "Shield", assets.quad, new Material(assets.shield), 3);
            shield.gameObject.SetActive(false);

            // Drawn above bolts (15) and the laser (14), so shots appear to leave the barrel.
            sat = new GameObject("Satellite").transform;
            sat.SetParent(transform, false);
            rig = new GameObject("Rig").transform;
            rig.SetParent(sat, false);
            for (int i = 0; i < barrels.Length; i++)
            {
                barrelSprites[i] = Sprite(rig, "Barrel" + i, assets.satBarrel, null, 16);
                barrels[i] = barrelSprites[i].transform;
                heatGlows[i] = Sprite(barrels[i], "Heat", assets.softCircle, assets.glow, 18);
                heatGlows[i].transform.localScale = new Vector3(0.34f, 0.62f, 1f);
                heatGlows[i].color = Palette.Meteor.WithAlpha(0f);
            }
            // Lab modules, hidden until their research is bought.
            thruster = Sprite(rig, "Thruster", assets.softCircle, assets.glow, 15);
            for (int i = 0; i < armor.Length; i++) armor[i] = Sprite(rig, "Armor" + i, assets.quad, null, i < 2 ? 18 : 16);
            for (int i = 0; i < brakes.Length; i++) brakes[i] = Sprite(barrels[i], "Brake", assets.quad, null, 17);
            magnetRing = Sprite(rig, "Magnet", assets.ring, assets.glow, 19);
            scanPivot = new GameObject("Scanner").transform;
            scanPivot.SetParent(rig, false);
            scanRing = Sprite(scanPivot, "Ring", assets.ring, assets.glow, 19);
            scanSweep = Sprite(scanPivot, "Sweep", assets.quad, assets.glow, 19);
            for (int i = 0; i < escorts.Length; i++)
            {
                escorts[i] = Sprite(transform, "Escort" + i, assets.satBody, null, 4);
                escorts[i].color = Palette.GoldLight;
                escorts[i].gameObject.SetActive(false);
            }
            satBody = Sprite(rig, "Body", assets.satBody, null, 17);
            core = Sprite(rig, "Core", assets.softCircle, assets.glow, 18);
            core.transform.localPosition = new Vector3(0, CoreY, 0);
            core.color = Palette.Plasma;
            lens = Sprite(rig, "Lens", assets.ring, assets.glow, 19);
            lens.transform.localPosition = new Vector3(0, BarrelTipY - 0.03f, 0);
            lens.gameObject.SetActive(false);
            foreach (var part in sat.GetComponentsInChildren<SpriteRenderer>(true)) { satParts.Add(part); satOrders.Add(part.sortingOrder); }
            LayoutBarrels();
        }

        // Combat pose: on the orbit radius, barrel pointing away from the planet, drawn in front of everything.
        void DockSatellite()
        {
            if (rig == null) return;
            rig.DOKill();
            rig.localPosition = new Vector3(0, orbit, 0);
            rig.localRotation = Quaternion.identity;
            rig.localScale = Vector3.one * SatScale;
            SetBehind(false);
        }

        void SetBehind(bool value)
        {
            if (behind == value) return;
            behind = value;
            for (int i = 0; i < satParts.Count; i++) satParts[i].sortingOrder = satOrders[i] + (value ? BehindOrderShift : 0);
        }

        // Satellite colour scheme (SkinService): the core glow and a tint over the hull and solar panels.
        public void ApplySkin(SkinConfig skin)
        {
            if (skin == null || core == null) return;
            coreColor = skin.Core;
            core.color = coreColor;
            satBody.color = skin.Panel;
            foreach (var b in barrelSprites) if (b != null) b.color = Color.white;
        }

        void LayoutBarrels()
        {
            bool twin = barrelCount > 1;
            barrels[1].gameObject.SetActive(twin);
            float x = twin ? 0.075f : 0f;
            for (int i = 0; i < barrels.Length; i++)
            {
                barrels[i].DOKill();
                barrels[i].localPosition = new Vector3(i == 0 ? -x : x, BarrelY, 0);
                // Cannon Core research: a thicker, slightly longer barrel.
                barrels[i].localScale = new Vector3((twin ? 0.82f : 1f) * (1f + 0.07f * labCannon), 1f + 0.03f * labCannon, 1f);
            }
        }

        // Shows what the research lab has bought. Hull Plating: armour plates; Cannon Core: heavier barrel and a muzzle
        // brake; Reactor: a thruster flame; Gold Magnet: a gold coil on the left wing; Scanner: a sweeping dish on the
        // right wing; Salvage Drones: small gold escorts circling the planet.
        public void ApplyResearch(bool celebrate = false)
        {
            if (rig == null || thruster == null) return;
            labHull = ResearchService.Level("hull"); labMagnet = ResearchService.Level("magnet"); labCannon = ResearchService.Level("cannon");
            labReactor = ResearchService.Level("reactor"); labScanner = ResearchService.Level("scanner"); labSalvage = ResearchService.Level("salvage");
            int key = labHull + labMagnet * 6 + labCannon * 36 + labReactor * 216 + labScanner * 1296 + labSalvage * 7776;
            bool changed = key != labKey;
            labKey = key;

            // Armour: shoulder plates from level 1, wing-edge plates from level 3; both thicken with levels.
            for (int i = 0; i < armor.Length; i++)
            {
                bool outer = i >= 2;
                bool on = labHull >= (outer ? 3 : 1);
                armor[i].gameObject.SetActive(on);
                float side = i % 2 == 0 ? -1f : 1f;
                armor[i].color = outer ? ArmorLight : ArmorDark;
                armor[i].transform.localPosition = outer ? new Vector3(side * 0.505f, 0f, 0) : new Vector3(side * 0.2f, -0.02f, 0);
                armor[i].transform.localScale = outer ? new Vector3(0.022f + 0.006f * (labHull - 3), 0.34f, 1f) : new Vector3(0.03f + 0.008f * labHull, 0.2f + 0.02f * labHull, 1f);
            }
            foreach (var brake in brakes)
            {
                brake.gameObject.SetActive(labCannon >= 3);
                brake.color = ArmorLight;
                brake.transform.localPosition = new Vector3(0, BarrelTipY - BarrelY - 0.075f, 0);
                brake.transform.localScale = new Vector3(0.17f, 0.03f, 1f);
            }
            thruster.gameObject.SetActive(labReactor > 0);
            thruster.transform.localPosition = new Vector3(0, -0.27f - 0.012f * labReactor, 0);
            magnetRing.gameObject.SetActive(labMagnet > 0);
            magnetRing.transform.localPosition = new Vector3(-0.375f, 0, 0);
            scanPivot.gameObject.SetActive(labScanner > 0);
            scanPivot.localPosition = new Vector3(0.375f, 0, 0);
            float dish = 0.16f + 0.022f * labScanner;
            scanRing.transform.localScale = Vector3.one * dish;
            scanSweep.transform.localScale = new Vector3(0.014f, dish * 0.42f, 1f);
            scanSweep.transform.localPosition = new Vector3(0, dish * 0.21f, 0);
            scanSweep.color = Palette.Xp.WithAlpha(0.9f);
            LayoutBarrels();
            if (celebrate && changed && sat.gameObject.activeInHierarchy && !idle)
            {
                rig.DOKill(true);
                rig.localScale = Vector3.one * SatScale;
                rig.DOPunchScale(Vector3.one * 0.25f, 0.35f, 6, 0.6f).SetUpdate(true);
            }
        }

        void TickResearch()
        {
            float t = Time.unscaledTime;
            if (thruster.gameObject.activeSelf)
            {
                float flicker = 0.85f + 0.15f * Mathf.Sin(t * 23f) * Mathf.Sin(t * 7.3f);
                thruster.transform.localScale = new Vector3(0.1f + 0.022f * labReactor, (0.16f + 0.05f * labReactor) * flicker, 1f);
                thruster.color = Flame.WithAlpha(0.55f + 0.08f * labReactor);
            }
            if (magnetRing.gameObject.activeSelf)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(t * 2.4f);
                magnetRing.transform.localScale = Vector3.one * ((0.15f + 0.022f * labMagnet) * (0.92f + 0.12f * pulse));
                magnetRing.color = Palette.Gold.WithAlpha(0.55f + 0.35f * pulse);
            }
            if (scanPivot.gameObject.activeSelf)
            {
                scanPivot.localRotation = Quaternion.Euler(0, 0, -t * (70f + 14f * labScanner));
                scanRing.color = Palette.Xp.WithAlpha(0.55f);
            }
        }

        void TickEscorts()
        {
            float t = Time.unscaledTime;
            int count = Escort ? Mathf.Min(escorts.Length, (labSalvage + 1) / 2) : 0;
            for (int i = 0; i < escorts.Length; i++)
            {
                bool on = i < count;
                if (escorts[i].gameObject.activeSelf != on) escorts[i].gameObject.SetActive(on);
                if (!on) continue;
                float angle = t * (0.5f - 0.07f * i) * (i == 1 ? -1f : 1f) + i * 2.1f;
                float orbitRadius = radius * (1.13f + 0.07f * i);
                var tr = escorts[i].transform;
                tr.localPosition = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * orbitRadius;
                tr.localRotation = Quaternion.Euler(0, 0, angle * Mathf.Rad2Deg + (i == 1 ? 180f : 0f));
                tr.localScale = Vector3.one * 0.3f;
            }
        }

        static SpriteRenderer Sprite(Transform parent, string name, Sprite sprite, Material material, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            if (material != null) sr.sharedMaterial = material;
            sr.sortingOrder = order;
            return sr;
        }

        public void Setup(PlanetConfig config, Texture2D map, float collisionRadius, bool showTurret = true)
        {
            Config = config;
            radius = collisionRadius * config.visualScale;
            float quad = radius * 2f / SphereFill;
            body.transform.localScale = Vector3.one * quad;
            bodyMaterial.SetTexture(MainTex, map);
            bodyMaterial.SetColor(Atmo, config.AtmosphereColor);
            bodyMaterial.SetFloat(Spin, config.spin);
            bodyMaterial.SetFloat(Flash, 0);
            halo.transform.localScale = Vector3.one * radius * 4.2f;
            halo.color = config.AtmosphereColor.WithAlpha(0.2f);
            bool ring = config.ring > 0;
            ringBack.gameObject.SetActive(ring); ringFront.gameObject.SetActive(ring);
            ringBack.transform.localScale = ringFront.transform.localScale = Vector3.one * radius * 4.6f;
            ringBack.transform.localRotation = ringFront.transform.localRotation = Quaternion.Euler(0, 0, -14f);
            shield.transform.localScale = Vector3.one * radius * 2.9f;
            sat.gameObject.SetActive(showTurret);
            Escort = true;
            ApplyResearch();
            orbit = radius + OrbitGap;
            if (!idle) DockSatellite();
            damage = damageShown = 0;
            bodyMaterial.SetFloat(DamageId, 0);
            UpdateBurns(true);
        }

        // 0 = whole, 1 = one hit from the end. Cracks fade in; fires light one by one and keep their place.
        public void SetDamage(float value)
        {
            value = Mathf.Clamp01(value);
            if (Mathf.Approximately(value, damage)) return;
            damage = value;
            UpdateBurns(false);
        }

        void UpdateBurns(bool clear)
        {
            int want = damage <= 0.01f ? 0 : damage < 0.5f ? 1 : damage < 0.75f ? 2 : 3;
            for (int i = 0; i < burns.Length; i++)
            {
                bool on = i < want;
                if (on && burns[i] == null && assets != null && assets.planetBurn != null)
                {
                    burns[i] = Instantiate(assets.planetBurn, pivot);
                    float a = BurnAngles[i] * Mathf.Deg2Rad;
                    burns[i].transform.localPosition = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * (radius * 0.86f);
                    burns[i].transform.localRotation = Quaternion.Euler(0, 0, BurnAngles[i]);
                }
                if (burns[i] == null) continue;
                float ang = BurnAngles[i] * Mathf.Deg2Rad;
                burns[i].transform.localPosition = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0) * (radius * 0.86f);
                if (on && !burns[i].isPlaying) burns[i].Play(true);
                else if (!on && burns[i].isPlaying) burns[i].Stop(true, clear ? ParticleSystemStopBehavior.StopEmittingAndClear : ParticleSystemStopBehavior.StopEmitting);
                else if (!on && clear) burns[i].Clear(true);
            }
        }

        // What the bought upgrades change on the satellite: a second barrel (double shot), a focusing lens on the
        // muzzle (laser), a hotter-running barrel (rapid fire) and a larger core (damage boost).
        public void SetLoadout(int doubleShot, int rapidFire, int laser, int damageBoost)
        {
            int key = doubleShot + rapidFire * 10 + laser * 100 + damageBoost * 1000;
            if (key == loadoutKey) return;
            bool grew = loadoutKey >= 0 && key > loadoutKey;
            loadoutKey = key;
            barrelCount = doubleShot > 0 ? 2 : 1;
            LayoutBarrels();
            heatCap = Mathf.Clamp01(rapidFire / 3f);
            lens.gameObject.SetActive(laser > 0);
            coreSize = CoreBase * (1f + 0.14f * damageBoost);
            if (laser <= 0) laserReady = -1f;
            if (grew && !idle && sat.gameObject.activeInHierarchy)
            {
                rig.DOKill(true);
                rig.localScale = Vector3.one * SatScale;
                rig.DOPunchScale(Vector3.one * 0.3f, 0.35f, 6, 0.6f).SetUpdate(true);
            }
        }

        // Called every frame during a run: drives the barrel heat, the core and the laser lens.
        public void SetWeaponState(bool firing, float laserReady, bool laserOn)
        {
            this.firing = firing; this.laserReady = laserReady; this.laserOn = laserOn;
        }

        void LateUpdate()
        {
            if (thruster != null && escorts[0] != null) TickEscorts();
            // A script reload during play in the editor rebuilds the readonly arrays empty; skip until the next run.
            if (sat == null || core == null || lens == null || barrelSprites[0] == null || !sat.gameObject.activeSelf) return;
            float dt = Time.unscaledDeltaTime;
            if (idle)
            {
                firing = false; laserOn = false;
                idlePhase += IdleOrbitSpeed * dt;
                float c = Mathf.Cos(idlePhase), s = Mathf.Sin(idlePhase);
                float a = radius * 1.2f, b = radius * 0.3f;
                sat.localRotation = Quaternion.Euler(0, 0, IdleTilt);
                rig.localPosition = new Vector3(c * a, s * b, 0);
                // The barrel leads along the path; the far half of the ellipse is drawn behind the planet.
                rig.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(c * b, -s * a) * Mathf.Rad2Deg - 90f);
                rig.localScale = Vector3.one * (SatScale * IdleScale * (1f - 0.12f * s));
                SetBehind(s > 0f);
            }
            else
            {
                // A short lag reads as mass; while firing it is tightened so shots leave from the barrel.
                satAngle = Mathf.LerpAngle(satAngle, satTarget, 1f - Mathf.Exp(-(firing ? 45f : 24f) * dt));
                sat.localRotation = Quaternion.Euler(0, 0, satAngle);
            }

            if (thruster != null) TickResearch();
            float game = Time.deltaTime;
            if (!Mathf.Approximately(damageShown, damage))
            {
                damageShown = Mathf.MoveTowards(damageShown, damage, Time.unscaledDeltaTime * 1.5f);
                bodyMaterial.SetFloat(DamageId, damageShown);
            }
            heat = Mathf.MoveTowards(heat, firing ? heatCap : 0f, game * (firing ? 0.55f : 0.8f));
            for (int i = 0; i < barrels.Length; i++)
            {
                barrelSprites[i].color = Color.Lerp(Color.white, HeatTint, heat * 0.75f);
                heatGlows[i].color = Palette.Meteor.WithAlpha(heat * 0.9f);
            }

            coreKick = Mathf.MoveTowards(coreKick, 0f, game * 5f);
            float breathe = 1f + 0.07f * Mathf.Sin(Time.unscaledTime * 3.2f);
            core.transform.localScale = Vector3.one * (coreSize * breathe * (1f + 0.55f * coreKick));

            if (lens.gameObject.activeSelf)
            {
                // Dim while charging, pulsing when the beam is ready, flared while it fires.
                bool ready = laserReady >= 1f;
                float glow = laserOn ? 1f : ready ? 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 9f) : 0.12f + 0.38f * Mathf.Clamp01(laserReady);
                lens.color = Palette.Xp.WithAlpha(glow);
                lens.transform.localScale = Vector3.one * (laserOn ? 0.5f : ready ? 0.36f : 0.3f);
            }
        }

        // Texture LOD from the on-screen size keeps the equirect seam and far zoom free of shimmer.
        public void UpdateLod(Camera camera)
        {
            if (camera == null) return;
            float pixels = radius * 2f / (camera.orthographicSize * 2f) * Screen.height;
            var tex = bodyMaterial.GetTexture(MainTex);
            float width = tex != null ? tex.width : 1024;
            bodyMaterial.SetFloat(Lod, Mathf.Max(0, Mathf.Log(width / Mathf.Max(32f, pixels * 3.14f), 2f)));
        }

        public void Aim(Vector2 direction)
        {
            satTarget = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
        }

        // Where shots start for the rules (unchanged by the satellite, so no meteor near the surface can slip past).
        public Vector2 Muzzle(Vector2 direction) => (Vector2)transform.position + direction.normalized * (radius * 1.12f);
        // Where they are seen to start: the barrel tip. Shots stay hidden until they have passed SatelliteDistance.
        public Vector2 MuzzleTip(Vector2 direction) => (Vector2)transform.position + direction.normalized * (orbit + BarrelTipY * SatScale);
        public float SatelliteDistance => orbit;
        public float BarrelSpacing => barrelCount > 1 ? 0.075f * SatScale : 0f;

        public void Recoil()
        {
            for (int i = 0; i < barrelCount; i++)
            {
                barrels[i].DOKill(true);
                barrels[i].DOPunchPosition(new Vector3(0, -0.09f, 0), 0.12f, 6, 0.5f);
            }
            coreKick = 1f;
        }

        public void Hit(Color color)
        {
            flashTween?.Kill();
            bodyMaterial.SetColor(FlashColor, color);
            bodyMaterial.SetFloat(Flash, 1);
            flashTween = DOTween.To(() => bodyMaterial.GetFloat(Flash), v => bodyMaterial.SetFloat(Flash, v), 0f, 0.45f);
            pivot.DOKill(true);
            pivot.localScale = Vector3.one;
            pivot.DOPunchScale(new Vector3(-0.14f, -0.14f, 0), 0.35f, 7, 0.7f);
        }

        public void Pulse(float amount = 0.08f)
        {
            pivot.DOKill(true);
            pivot.localScale = Vector3.one;
            pivot.DOPunchScale(Vector3.one * amount, 0.3f, 6, 0.6f);
        }

        public void SetShield(bool on, Color color, bool animate = true)
        {
            shieldTween?.Kill();
            var t = shield.transform;
            if (on)
            {
                shield.gameObject.SetActive(true);
                shield.color = color;
                if (!animate) { t.localScale = Vector3.one * radius * 2.9f; return; }
                t.localScale = Vector3.one * radius * 1.6f;
                shieldTween = t.DOScale(radius * 2.9f, 0.45f).SetEase(Ease.OutBack);
            }
            else if (shield.gameObject.activeSelf)
            {
                if (!animate) { shield.gameObject.SetActive(false); return; }
                shieldTween = t.DOScale(radius * 3.6f, 0.25f).SetEase(Ease.OutQuad).OnComplete(() => shield.gameObject.SetActive(false));
            }
        }

        public bool ShieldVisible => shield.gameObject.activeSelf;

        void OnDestroy()
        {
            flashTween?.Kill(); shieldTween?.Kill();
            if (bodyMaterial) Destroy(bodyMaterial);
        }
    }
}
