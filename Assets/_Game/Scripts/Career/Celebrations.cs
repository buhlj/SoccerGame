using System;
using System.Collections;
using System.Collections.Generic;
using SoccerGame.Core;
using UnityEngine;

namespace SoccerGame.Career
{
    /// <summary>
    /// Jubelscener efter mål, animeret i kode på en PlayerFigure.
    /// Kampen kan kalde Celebrations.Play(figur, profil.celebration, () => ...) efter et mål.
    ///
    /// Animationerne flytter kun figurens led (Hips m.fl.), ikke selve figurens transform,
    /// så spilleren står samme sted som før, når jubelen er færdig.
    /// Figurens "frem" er +z i figurens egen retning.
    /// </summary>
    public static class Celebrations
    {
        /// <summary>Loc-nøgler til navnene. Rækkefølgen er den samme som tallet i profilen.</summary>
        public static readonly string[] NameKeys =
        {
            "cel_knee_slide", "cel_airplane", "cel_backflip", "cel_siuu", "cel_dance", "cel_sky",
        };

        public static int Count => NameKeys.Length;

        public static string GetName(int index) => Loc.Get(NameKeys[PlayerProfile.Wrap(index, Count)]);

        /// <summary>Starter en jubelscene. onDone kaldes, når den er færdig (ikke hvis den bliver stoppet).</summary>
        public static void Play(PlayerFigure fig, int index, Action onDone = null)
        {
            if (fig == null) return;
            Stop(fig);
            if (!fig.isActiveAndEnabled) { onDone?.Invoke(); return; }
            fig.celebration = fig.StartCoroutine(Run(fig, PlayerProfile.Wrap(index, Count), onDone));
        }

        public static bool IsPlaying(PlayerFigure fig) => fig != null && fig.celebration != null;

        /// <summary>Stopper en jubelscene og sætter figuren tilbage i hvilestilling.</summary>
        public static void Stop(PlayerFigure fig)
        {
            if (fig == null || fig.celebration == null) return;
            fig.StopCoroutine(fig.celebration);
            fig.celebration = null;
            fig.ResetPose();
        }

        static IEnumerator Run(PlayerFigure fig, int index, Action onDone)
        {
            fig.ResetPose();
            IEnumerator steps;
            switch (index)
            {
                case 0: steps = KneeSlide(fig); break;
                case 1: steps = Airplane(fig); break;
                case 2: steps = Backflip(fig); break;
                case 3: steps = JumpSpin(fig); break;
                case 4: steps = Dance(fig); break;
                default: steps = HeartAndSky(fig); break;
            }
            var anim = Flatten(steps);
            while (anim.MoveNext()) yield return anim.Current;

            // Glid roligt tilbage til hvilestilling
            fig.CapturePose();
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.45f)
            {
                fig.BlendToRest(t);
                yield return null;
            }
            fig.ResetPose();
            fig.celebration = null;
            onDone?.Invoke();
        }

        // ---------- Hjælpere ----------

        /// <summary>
        /// Kører indlejrede faser i én og samme coroutine (i stedet for at Unity starter nye),
        /// så StopCoroutine altid stopper det hele.
        /// </summary>
        static IEnumerator Flatten(IEnumerator root)
        {
            var stack = new Stack<IEnumerator>();
            stack.Push(root);
            while (stack.Count > 0)
            {
                var top = stack.Peek();
                if (!top.MoveNext()) { stack.Pop(); continue; }
                var nested = top.Current as IEnumerator;
                if (nested != null) { stack.Push(nested); continue; }
                yield return top.Current;
            }
        }

        /// <summary>Kører fra 0 til 1 over 'seconds' og kalder pose(k) hver frame.</summary>
        static IEnumerator Phase(float seconds, Action<float> pose)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                pose(t / seconds);
                yield return null;
            }
            pose(1f);
        }

        /// <summary>Løbebevægelse: ben og arme svinger modsat hinanden.</summary>
        static void RunPose(PlayerFigure fig, float time, float amount)
        {
            float s = Mathf.Sin(time * 14f) * amount;
            fig.SetLegs(35f * s, -35f * s);
            fig.SetArms(-40f * s, 8f, 40f * s, 8f);
        }

        static float Bounce(float time, float speed, float height) => Mathf.Abs(Mathf.Sin(time * speed)) * height;

        static float Ease(float k) => Mathf.SmoothStep(0f, 1f, k);

        // ---------- 0: Knæglid ----------

        static IEnumerator KneeSlide(PlayerFigure fig)
        {
            float clock = 0f;
            // Løb frem
            yield return Phase(0.7f, k =>
            {
                clock += Time.deltaTime;
                fig.SetBody(new Vector3(0f, Bounce(clock, 7f, 0.05f), k * 0.6f), new Vector3(10f, 0f, 0f));
                RunPose(fig, clock, 1f);
            });
            // Ned på knæ og glid frem med armene ud
            yield return Phase(1.1f, k =>
            {
                float drop = Ease(Mathf.Clamp01(k * 3f));
                float slide = 0.6f + (1f - (1f - k) * (1f - k)) * 0.9f; // bremser op
                fig.SetBody(new Vector3(0f, -0.42f * drop, slide), new Vector3(0f, 0f, 0f));
                fig.SetLegs(-62f * drop, -62f * drop);
                fig.SetSpine(new Vector3(-25f * drop, 0f, 0f));
                fig.SetHead(new Vector3(-20f * drop, 0f, 0f));
                fig.SetArms(60f * drop, 70f * drop, 60f * drop, 70f * drop);
            });
            // Bliv siddende og knyt hænderne mod himlen
            float t0 = 0f;
            yield return Phase(1.0f, k =>
            {
                t0 += Time.deltaTime;
                float pump = Mathf.Sin(t0 * 10f) * 12f;
                fig.SetArms(150f + pump, 25f, 150f - pump, 25f);
                fig.SetHead(new Vector3(-30f, 0f, 0f));
            });
        }

        // ---------- 1: Flyveren ----------

        static IEnumerator Airplane(PlayerFigure fig)
        {
            const float radius = 1.1f;
            float clock = 0f;
            // Armene ud som vinger
            yield return Phase(0.35f, k => fig.SetArms(0f, 90f * Ease(k), 0f, 90f * Ease(k)));
            // Løb én tur rundt i en cirkel og kom tilbage til start
            yield return Phase(3.2f, k =>
            {
                clock += Time.deltaTime;
                float a = Ease(k) * Mathf.PI * 2f;
                // Cirklens centrum ligger til venstre for figuren, så den starter og slutter i (0, 0)
                var pos = new Vector3(-(radius - radius * Mathf.Cos(a)), Bounce(clock, 7f, 0.05f), radius * Mathf.Sin(a));
                float heading = -a * Mathf.Rad2Deg;             // kig i løberetningen
                float bank = Mathf.Sin(k * Mathf.PI) * 22f;     // læn ind i svinget
                fig.SetBody(pos, new Vector3(8f, heading, bank));
                float s = Mathf.Sin(clock * 14f);
                fig.SetLegs(35f * s, -35f * s);
                fig.SetArms(0f, 90f + Mathf.Sin(clock * 3f) * 6f, 0f, 90f - Mathf.Sin(clock * 3f) * 6f);
            });
        }

        // ---------- 2: Baglæns salto ----------

        static IEnumerator Backflip(PlayerFigure fig)
        {
            // Sæt af
            yield return Phase(0.35f, k =>
            {
                float c = Ease(k);
                fig.SetBody(new Vector3(0f, -0.2f * c, 0f), new Vector3(15f * c, 0f, 0f));
                fig.SetArms(-40f * c, 10f, -40f * c, 10f);
                fig.SetLegs(25f * c, 25f * c);
            });
            // Salto: hop op og drej én gang baglæns
            const float air = 0.85f;
            yield return Phase(air, k =>
            {
                float y = 4f * 1.1f * k * (1f - k); // parabel, 1,1 m højt
                float flip = -360f * Ease(k);
                fig.SetBody(new Vector3(0f, y - 0.2f * (1f - k), -0.4f * k), new Vector3(flip, 0f, 0f));
                float tuck = Mathf.Sin(k * Mathf.PI);
                fig.SetLegs(70f * tuck, 70f * tuck);
                fig.SetArms(40f + 50f * tuck, 20f, 40f + 50f * tuck, 20f);
            });
            // Land og stræk armene op
            yield return Phase(0.3f, k =>
            {
                float c = Mathf.Sin(k * Mathf.PI);
                fig.SetBody(new Vector3(0f, -0.15f * c, -0.4f), Vector3.zero);
                fig.SetLegs(15f * c, 15f * c);
                fig.SetArms(170f * Ease(k), 20f, 170f * Ease(k), 20f);
            });
            yield return Phase(0.8f, k =>
            {
                fig.SetBody(new Vector3(0f, 0f, -0.4f), Vector3.zero);
                fig.SetArms(170f, 20f, 170f, 20f);
                fig.SetHead(new Vector3(-15f, 0f, 0f));
            });
        }

        // ---------- 3: Hop og drej ("Siuuu") ----------

        static IEnumerator JumpSpin(PlayerFigure fig)
        {
            float clock = 0f;
            // Et par hurtige skridt frem
            yield return Phase(0.6f, k =>
            {
                clock += Time.deltaTime;
                fig.SetBody(new Vector3(0f, Bounce(clock, 7f, 0.05f), k * 0.6f), Vector3.zero);
                RunPose(fig, clock, 1f);
            });
            // Hop og drej en halv omgang i luften
            yield return Phase(0.6f, k =>
            {
                float y = 4f * 0.75f * k * (1f - k);
                fig.SetBody(new Vector3(0f, y, 0.6f), new Vector3(0f, 180f * Ease(k), 0f));
                fig.SetLegs(10f, 10f);
                fig.SetArms(90f + 60f * Mathf.Sin(k * Mathf.PI), 30f, 90f + 60f * Mathf.Sin(k * Mathf.PI), 30f);
            });
            // Land med spredte ben og armene skudt ned og ud: "Siuuu!" (nu ses nummeret på ryggen)
            yield return Phase(0.25f, k =>
            {
                float c = Ease(k);
                fig.SetBody(new Vector3(0f, -0.12f * c, 0.6f), new Vector3(0f, 180f, 0f));
                fig.SetLeg(false, 0f, 18f * c);
                fig.SetLeg(true, 0f, 18f * c);
                fig.SetArms(-25f * c, 40f * c, -25f * c, 40f * c);
                fig.SetSpine(new Vector3(-12f * c, 0f, 0f));
                fig.SetHead(new Vector3(-20f * c, 0f, 0f));
            });
            yield return Phase(1.1f, k => { });
            // Vend om igen
            yield return Phase(0.5f, k =>
            {
                float c = Ease(k);
                fig.SetBody(new Vector3(0f, -0.12f * (1f - c), 0.6f), new Vector3(0f, 180f + 180f * c, 0f));
                fig.SetLeg(false, 0f, 18f * (1f - c));
                fig.SetLeg(true, 0f, 18f * (1f - c));
                fig.SetArms(-25f * (1f - c), 40f * (1f - c), -25f * (1f - c), 40f * (1f - c));
                fig.SetSpine(new Vector3(-12f * (1f - c), 0f, 0f));
                fig.SetHead(new Vector3(-20f * (1f - c), 0f, 0f));
            });
        }

        // ---------- 4: Sejrsdans ----------

        static IEnumerator Dance(PlayerFigure fig)
        {
            float clock = 0f;
            yield return Phase(3.6f, k =>
            {
                clock += Time.deltaTime;
                float beat = clock * 2f * Mathf.PI * 2f; // to slag i sekundet
                float sway = Mathf.Sin(beat * 0.5f);
                fig.SetBody(new Vector3(sway * 0.12f, Bounce(clock, Mathf.PI * 2f, 0.08f), 0f), new Vector3(0f, sway * 25f, -sway * 8f));
                fig.SetSpine(new Vector3(0f, 0f, sway * 10f));
                fig.SetHead(new Vector3(0f, 0f, -sway * 15f));
                // Armene vifter skiftevis op
                float up = Mathf.Sin(beat * 0.5f);
                fig.SetArms(90f + 70f * up, 40f, 90f - 70f * up, 40f);
                fig.SetLeg(false, Mathf.Max(0f, Mathf.Sin(beat)) * 30f, 8f);
                fig.SetLeg(true, Mathf.Max(0f, -Mathf.Sin(beat)) * 30f, 8f);
            });
        }

        // ---------- 5: Hjerte og peg mod himlen ----------

        static IEnumerator HeartAndSky(PlayerFigure fig)
        {
            // Hjertehænder foran brystet
            yield return Phase(0.4f, k =>
            {
                float c = Ease(k);
                fig.SetArms(80f * c, -28f * c, 80f * c, -28f * c);
            });
            float clock = 0f;
            yield return Phase(1.2f, k =>
            {
                clock += Time.deltaTime;
                float beat = 1f + Mathf.Max(0f, Mathf.Sin(clock * 9f)) * 0.06f; // hjertet "banker"
                fig.SetArms(80f * beat, -28f, 80f * beat, -28f);
                fig.SetBody(new Vector3(0f, Bounce(clock, 4.5f, 0.03f), 0f), Vector3.zero);
            });
            // Begge pegefingre mod himlen, kig op og drej langsomt rundt
            yield return Phase(0.4f, k =>
            {
                float c = Ease(k);
                fig.SetArms(Mathf.Lerp(80f, 175f, c), Mathf.Lerp(-28f, 12f, c), Mathf.Lerp(80f, 175f, c), Mathf.Lerp(-28f, 12f, c));
                fig.SetHead(new Vector3(-35f * c, 0f, 0f));
                fig.SetSpine(new Vector3(-10f * c, 0f, 0f));
            });
            yield return Phase(1.6f, k =>
            {
                fig.SetBody(Vector3.zero, new Vector3(0f, 360f * Ease(k), 0f));
                fig.SetArms(175f, 12f, 175f, 12f);
            });
        }
    }
}
