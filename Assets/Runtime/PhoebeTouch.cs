using UnityEngine;
using static UnityEngine.Mathf;

namespace Phoebe
{
    internal sealed partial class PhoebeRig
    {
        float? liftedAt;
        float carrySway, carryLean, carryFeet;

        void HatGrip(bool right, out Vector2 hand, out Vector2 elbow)
        {
            hand = right ? CoatPoint(hat,747,321)+new Vector2(-6,31) :
                           CoatPoint(hat,121,306)+new Vector2(6,31);
            elbow = right ? new Vector2(706,hand.y+158) : new Vector2(183,hand.y+160);
        }

        void ResetTouch()
        {
            wink.Pose();
            props.redL.Show(false);
            props.redR.Show(false);
            liftedAt = null;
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
                    carryFeet = Sin(age * 5.5f - .72f) * (11 + 4 * Sin(age * 1.9f));
                    carrySway = sway;
                    carryLean = -lookX * .32f + sway * 2.8f;
                    body.localRotation = Quaternion.Euler(0, 0, carryLean);
                    l.Pose(carryFeet + 1, 0, -8 - 15 * Max(0, sway));
                    r.Pose(carryFeet - 1, 0, -8 - 15 * Max(0, -sway));
                }
                coat.Pose(breath * .9f - sway * 1.4f, 0, breath * 5 + 8 * tug);
                face.Pose(1.4f * drift + 2.5f * sway, 0, 36 * reach + 9 * tug);
                hat.Pose(1.35f * drift - 2.3f * sway, -5 * sway, breath * 6 + 65 * reach + 17 * tug);
                locks.Pose(1.4f * drift - 2 * sway);
                // Bring the brim to her fingertips. The elbows track outside
                // the cheeks, leaving the shoulders connected below the chin.
                HatGrip(false,out var left,out var elbowL);
                HatGrip(true,out var right,out var elbowR);
                leftArm.Reach(left,elbowL,reach,true);
                rightArm.Reach(right,elbowR,reach,true);
                squeeze = tug > .68f;
                startled = !squeeze && (carry || age < .52f);
                smile = guard && age > 1.08f && progress < .88f;
            }
            else
            {
                if (!five || gestureRight) leftArm.Lower();
                if (!five || !gestureRight) rightArm.Lower();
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
                    (gestureRight ? handL : handR).Pose(side * -17 * reach);
                    var target=new Vector2((gestureRight?782:110)+side*pop*.55f,531-pop*.58f);
                    var elbow=new Vector2(gestureRight?697:195,657);
                    (gestureRight?rightArm:leftArm).Reach(target,elbow,reach,true,true,1+.13f*reach+.065f*hit);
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
