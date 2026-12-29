using UnityEngine;
using static UnityEngine.Mathf;

namespace Phoebe
{
    internal sealed partial class PhoebeRig
    {
        // The two-segment sleeves use the same atlas pieces as the shy pose.
        // Solve in the coat's unscaled design space so a nod, tilt, or squash
        // moves the palm with its contact point rather than sliding off the hat.
        sealed class TouchArm
        {
            readonly Bone upper, forearm, glove, sleeve;
            readonly Vector2 shoulder;
            readonly float side;

            internal TouchArm(PhoebeRig rig, bool right)
            {
                side = right ? 1 : -1;
                shoulder = new Vector2(right ? 555 : 338, 690);
                sleeve = right ? rig.handR : rig.handL;
                upper = rig.Part(rig.coat, "upperSleeve", 338, 690, 6, right ? 217 : 0, 0, right);
                forearm = rig.Part(rig.coat, "forearm", 280, 760, 14, 0, 0, right);
                glove = rig.Part(forearm, "glove", 280, 850, 13);
                Lower();
            }

            internal void Lower()
            {
                upper.Show(false);
                forearm.Show(false);
                sleeve.Show(true);
            }

            internal void Reach(Vector2 target, float lift, float palmScale = 1)
            {
                if (lift < .035f) { Lower(); return; }
                upper.Show(true);
                forearm.Show(true);
                sleeve.Show(false);

                // Sweep out past the cheek before extending. The elbow trails
                // behind the hand, bending outwards once it is above the head.
                Vector2 to = target - shoulder;
                float angle = Lerp(.39f, Atan2(side * to.x, to.y), lift);
                Vector2 ray = new Vector2(side * Sin(angle), Cos(angle));
                Vector2 bend = new Vector2(-side * Cos(angle), Sin(angle));
                Vector2 palm = shoulder + ray * Lerp(215, to.magnitude, lift * lift * lift);
                Vector2 elbow = Vector2.Lerp(shoulder, palm, .5f) + bend * (12 + 62 * lift);
                Vector2 up = elbow - shoulder;
                Vector2 down = palm - elbow;
                upper.Pose(Atan2(up.x, up.y) * Rad2Deg, 0, 0, 1, up.magnitude / 119);

                // Cuff at +90, glove pad at (+4,+36) from the wrist. Stretch
                // the cloth only, cancelling the inherited scale on the glove.
                float length = (down.magnitude - 36 * palmScale) / 90;
                forearm.Pose(Atan2(down.x, down.y) * Rad2Deg,
                    elbow.x - 280, elbow.y - 760, 1, length);
                glove.Pose(0, -4 * palmScale, 0, palmScale, palmScale / length);
            }
        }

        TouchArm touchLeft, touchRight;
        float? liftedAt;

        void ResetTouch()
        {
            touchLeft?.Lower();
            touchRight?.Lower();
            wink.Pose();
            props.redL.Show(false);
            props.redR.Show(false);
            liftedAt = null;
        }

        Vector2 BrimPoint(float x, float y)
        {
            var world = hat.t.TransformPoint(x - hat.origin.x, hat.origin.y - y, 0);
            var local = coat.t.InverseTransformPoint(world);
            return coat.origin + new Vector2(local.x, -local.y);
        }

        void DrawTouch(Act act, float age, float progress, float hold, float blink, float drift, float breath)
        {
            bool carry = act == Act.Lift, guard = act == Act.GuardHat;
            bool rub = act == Act.Rub, cheek = act == Act.Cheek, five = act == Act.HighFive;
            float side = gestureRight ? 1 : -1;
            // The motor may suspend its clock for as long as the mouse is held.
            if (carry)
            {
                if (!liftedAt.HasValue) liftedAt = time - age;
                age = Max(age, time - liftedAt.Value);
            }
            else liftedAt = null;

            if (touchLeft == null)
            {
                touchLeft = new TouchArm(this, false);
                touchRight = new TouchArm(this, true);
            }

            bool smile = false, shut = false, squeeze = false, startled = false;
            float eyePress = 0;
            if (carry || guard)
            {
                float reach = carry ? SmoothStep(0, 1, age / .24f) :
                    SmoothStep(0, 1, Min(age / .37f, (1 - progress) / .21f));
                float tug = carry ? Pulse(age, .31f, .24f) :
                    Pulse(age, .5f, .23f) + .55f * Pulse(age, .98f, .24f);
                float sway = carry ? Sin(age * 5.5f) : Sin(age * 7) * reach;
                handL.Pose(-3 * drift);
                handR.Pose(3 * drift);
                if (carry)
                {
                    // Swing both boots together. A little lag at the ankles
                    // keeps the motion going even when the cursor is stationary.
                    float swingFeet = Sin(age * 5.5f - .72f) * (11 + 4 * Sin(age * 1.9f));
                    body.localRotation = Quaternion.Euler(0, 0, -lookX * .32f + sway * 2.8f);
                    l.Pose(swingFeet + 1, 0, -8 - 15 * Max(0, sway));
                    r.Pose(swingFeet - 1, 0, -8 - 15 * Max(0, -sway));
                }
                coat.Pose(breath * .9f - sway * 1.4f, 0, breath * 5 + 8 * tug);
                face.Pose(1.4f * drift + 2.5f * sway, 0, 23 * reach + 8 * tug);
                hat.Pose(1.35f * drift - 2.3f * sway, -5 * sway, breath * 6 + 11 * reach + 14 * tug);
                locks.Pose(1.4f * drift - 2 * sway);
                // These are the two lower corners of piece-hat on Phoebe.svg.
                touchLeft.Reach(BrimPoint(122, 306), reach);
                touchRight.Reach(BrimPoint(735, 320), reach);
                squeeze = tug > .68f;
                startled = !squeeze && (carry || age < .52f);
                smile = guard && age > 1.08f && progress < .88f;
            }
            else
            {
                if (!five || gestureRight) touchLeft.Lower();
                if (!five || !gestureRight) touchRight.Lower();
                if (rub)
                {
                    float nestle = Sin(age * 6.9f) * hold;
                    float press = Pulse(age, .44f, .34f) + Pulse(age, 1.32f, .36f);
                    coat.Pose(breath * .9f + 1.6f * nestle, 0, 5 * breath + 14 * press);
                    face.Pose(drift + 7 * nestle, -19 * nestle, 19 * press - 9 * hold);
                    hat.Pose(drift - 2.5f * Sin(age * 6.9f - .6f) * hold, 7 * nestle, 9 * press);
                    locks.Pose(drift - 2 * nestle);
                    handL.Pose(-21 * hold + 6 * nestle);
                    handR.Pose(21 * hold + 6 * nestle);
                    shut = hold > .28f && age < 1.5f;
                    smile = hold > .28f && !shut;
                }
                if (cheek)
                {
                    eyePress = SmoothStep(0, 1, Min(age / .14f, (1 - progress) / .28f));
                    float push = eyePress * (.68f + .32f * Cos(age * 9));
                    face.Pose(drift + side * 6 * push, -side * 16 * push, 8 * push, 1 - .065f * push, 1 + .027f * push);
                    hat.Pose(1.35f * drift - side * 3 * push, side * 9 * push, 6 * breath);
                    handL.Pose(-16 * push);
                    handR.Pose(16 * push);
                }
                if (five)
                {
                    float reach = SmoothStep(0, 1, Min(age / .39f, (1 - progress) / .32f));
                    float hit = Pulse(age, .46f, .14f);
                    float bounce = Pulse(age, .64f, .18f);
                    float pop = 32 * hit - 15 * bounce;
                    coat.Pose(breath * .9f - side * 4 * reach, side * 12 * reach, 5 * breath - 12 * hit);
                    face.Pose(drift + side * 6 * reach, 0, 9 * bounce);
                    (gestureRight ? handL : handR).Pose(side * -32 * reach);
                    var target = new Vector2((gestureRight ? 748 : 145) + side * pop, 504 - pop);
                    (gestureRight ? touchRight : touchLeft).Reach(target, reach, 1 + .23f * reach + .11f * hit);
                    smile = age > .34f && age < 1.15f;
                }
            }

            bool winkNow = cheek && eyePress > .3f;
            bool regular = !smile && !shut && !squeeze;
            eyeL.Show(regular && (!winkNow || gestureRight));
            eyeR.Show(regular && (!winkNow || !gestureRight));
            eyeL.Pose(0, lookX, lookY, 1, blink);
            eyeR.Pose(0, lookX, lookY, 1, blink);
            wink.Pose(0, gestureRight ? 0 : -232, -7 * eyePress, gestureRight ? 1 : -1);
            wink.Show(winkNow);
            happy.Show(smile);
            closed.Show(shut);
            squint.Show(squeeze);
            starL.Show(startled && blink > .6f);
            starR.Show(startled && blink > .6f);
            brows.Pose(0, 0, startled ? -18 : 8 * eyePress + (shut ? 7 : 0));
            blush.Show(rub || five || guard || squeeze);
            props.redL.Show(winkNow && !gestureRight);
            props.redR.Show(winkNow && gestureRight);
            if (winkNow) (gestureRight ? props.redR : props.redL).Pose(0, -side * 11, 7, 1.06f, 1.15f);
            open.Show(startled);
            pout.Show(squeeze || winkNow);
            grin.Show(smile);
            grin.Pose(0, 0, 0, 1, .87f + .13f * Sin(age * 10));
            mouth.Show(!startled && !squeeze && !winkNow && !smile);
        }
    }
}
