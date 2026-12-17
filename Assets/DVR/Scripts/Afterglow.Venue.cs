using UnityEngine;
using static UnityEngine.Mathf;
using static DVR.StageMesh;

namespace DVR
{
    public sealed partial class Afterglow
    {
        private static readonly Color Ink = Tint(0x14142D), Brass = Tint(0xD39355), Blue = Tint(0x283555),
            Coral = Tint(0xFF6758, true), Ice = Tint(0x5AF6FF, true), Gold = Tint(0xFFE29A, true),
            Ivory = Tint(0xFFEDC9), Glass = Tint(0x10152A);

        private void BuildVenue(StageMesh mesh)
        {
            var center = Vector3.zero;
            mesh.Box(new(0,-.08f,0), new(16,.16f,16), Tint(0x363052));
            mesh.Box(new(0,5.62f,0), new(16,.24f,16), Ink);
            // Concentric inlay on the dance floor and suspended crown.
            for (int i = 0; i < 9; i++)
            {
                mesh.Ring(new(0,.004f,0), .35f + i*.48f, i%3 == 0 ? .035f : .012f, i%3 == 0 ? Gold : Brass);
                mesh.Ring(new(0,5.46f-i*.043f,0), .85f+i*.45f, .07f, i%2 == 0 ? Ice : Brass);
            }
            for (int i = 0; i < 48; i++)
            {
                float yaw = i*7.5f;
                var radial = Quaternion.Euler(0,yaw,0) * Vector3.forward;
                mesh.Box(radial*3.98f + Vector3.up*.004f, new(.035f,.006f,.65f), Brass, yaw);
                mesh.Box(radial*3.6f + Vector3.up*5.39f, new(.045f,.05f,6.8f), Blue, yaw);
                mesh.Box(radial*6.9f + Vector3.up*2.75f, new(.95f,5.5f,.18f), i%2==0 ? Blue : Ink, yaw);
                mesh.Box(radial*6.72f + Vector3.up*2.75f, new(.05f,5.5f,.08f), Brass, yaw);
                var light = i%2 == 0 ? Coral : Ice;
                float h = 1f + .82f * Cos(i * PI / 6);
                mesh.Box(radial*6.58f + Vector3.up*(2+.5f*h), new(.10f,h,.06f), light, yaw);
                mesh.Box(radial*6.58f + Vector3.up*4.68f, new(.92f,.058f,.1f), Gold, yaw);
                mesh.Box(radial*6.58f + Vector3.up*.12f, new(.92f,.06f,.09f), light, yaw);
                // Velvet banquettes with brass trim and table lamps.
                if (i%3 == 0)
                {
                    mesh.Box(radial*5.95f+Vector3.up*.53f, new(1.97f,1.06f,.36f), Tint(0x952D5B),yaw);
                    mesh.Box(radial*5.56f+Vector3.up*.24f, new(1.94f,.48f,.66f), Tint(0xB54261),yaw);
                    mesh.Box(radial*5.25f+Vector3.up*.13f, new(1.94f,.045f,.055f), Brass,yaw);
                    mesh.Box(radial*4.87f+Vector3.up*.35f, new(.09f,.7f,.09f), Brass,yaw);
                    mesh.Box(radial*4.87f+Vector3.up*.71f, new(.69f,.055f,.54f), Ink,yaw);
                    mesh.Orb(radial*4.87f+Vector3.up*.85f,new(.087f,.126f,.087f),Gold,8);
                }
            }
            // A striped setting sun, with a matching moon on the opposite wall.
            for (int side = -1; side <= 1; side += 2)
            {
                center = new Vector3(0,2.87f,5.72f*side);
                mesh.Ring(center,1.70f,.026f,Gold,true);
                mesh.Ring(center,1.83f,.018f,side>0 ? Coral : Ice,true);
                for (int i = -12; i <= 12; i++)
                {
                    float y = i*.12f;
                    var tint = Color.Lerp(side>0 ? Tint(0xFE346F,true) : Tint(0x7251EE,true),side>0 ? Gold : Ice,(i+12f)/24);
                    mesh.Box(center+Vector3.up*y,new(2* Sqrt(2.45f-y*y),.088f+i*.0022f,.055f),tint);
                }
            }
            mesh.Finish(transform,"Meridian Hall",material);
        }

        private sealed class Performer
        {
            public Transform body, head;
            public readonly Transform[] arm = new Transform[2], forearm = new Transform[2], leg = new Transform[2], shin = new Transform[2];

            public void Dance(float beat, float side)
            {
                float phase = beat*PI, bounce = Abs(Sin(phase)), step = Sin(phase*.5f);
                body.localPosition = new Vector3(side*(.92f+.23f*step),.934f-.074f*bounce,.19f*side*Cos(phase*.5f));
                float turn = SmoothStep(0,360,Clamp01((beat%16 - 12)/3));
                body.localRotation = Quaternion.Euler(6*bounce,side*(18+20*step+turn),side*7*step);
                head.localRotation = Quaternion.Euler(-7+9*bounce,side*(14-21*step),-12*side*step);
                for (int j = 0; j < 2; j++)
                {
                    float sign = j==0 ? -1 : 1, lift = Max(0,sign*step);
                    float swing = Sin(phase*.5f + side + j*PI);
                    arm[j].localRotation = Quaternion.Euler(34+32*swing,0,sign*(42+34*swing+57*Max(0,Cos(phase*.25f))));
                    forearm[j].localRotation = Quaternion.Euler(42+36*Cos(phase+side),0,sign*(18+17*swing));
                    leg[j].localRotation = Quaternion.Euler(12+lift*27+10*bounce,0,sign*9+side*10*step);
                    shin[j].localRotation = Quaternion.Euler(-21-36*lift-21*bounce,0,0);
                }
            }
        }

        private Performer BuildPerformer(StageMesh m, int side)
        {
            var suit = side<0 ? Tint(0x149CBC) : Tint(0xDE4256);
            var neon = side<0 ? Ice : Coral;
            var bot = new Performer();
            m.Orb(new(0,.205f,0),new(.238f,.305f,.155f),suit);
            m.Orb(new(0,.34f,0),new(.255f,.15f,.17f),Ivory);
            m.Orb(new(0,0,0),new(.18f,.115f,.14f),Ink);
            m.Box(new(0,.32f,-.164f),new(.15f,.075f,.019f),Glass);
            m.Box(new(0,.32f,-.176f),new(.11f,.027f,.012f),neon);
            m.Box(new(0,.26f,.158f),new(.23f,.28f,.09f),Ink);
            for (int i=-1; i<=1; i++) m.Box(new(0,.26f+i*.055f,.208f),new(.15f,.016f,.01f),neon);
            bot.body = m.Finish(transform,side<0 ? "Delta" : "Nova",material);
            m.Orb(Vector3.zero,new(.262f,.221f,.22f),Ivory,20);
            m.Orb(new(0,-.006f,-.091f),new(.244f,.158f,.176f),Glass,20);
            m.Box(new(0,.214f,0),new(.09f,.034f,.18f),suit);
            for (int j=0; j<2; j++)
            {
                int sign = j==0 ? -1 : 1;
                m.Orb(new(.08f*sign,.009f,-.257f),new(.024f,.046f,.014f),neon);
                m.Orb(new(.255f*sign,0,0),new(.054f,.113f,.112f),suit);
                m.Orb(new(.302f*sign,0,0),new(.015f,.062f,.063f),neon);
            }
            bot.head = m.Finish(bot.body,"Visor",material,new(0,.67f,0));
            for (int j=0; j<2; j++)
            {
                int sign = j==0 ? -1 : 1;
                m.Orb(Vector3.zero,Vector3.one*.102f,suit);
                m.Orb(new(0,-.146f,0),new(.068f,.158f,.068f),Ink);
                bot.arm[j] = m.Finish(bot.body,"Shoulder",material,new(.264f*sign,.35f,0));
                m.Orb(new(0,-.126f,0),new(.091f,.18f,.09f),Ivory);
                m.Ring(new(0,-.22f,0),.045f,.036f,neon);
                m.Orb(new(0,-.315f,0),new(.079f,.098f,.088f),suit);
                m.Orb(new(-sign*.067f,-.283f,-.052f),Vector3.one*.044f,Ink);
                bot.forearm[j] = m.Finish(bot.arm[j],"Gauntlet",material,new(0,-.29f,0));
                m.Orb(new(0,-.18f,0),new(.088f,.22f,.094f),Ink);
                bot.leg[j] = m.Finish(bot.body,"Hip",material,new(.115f*sign,0,0));
                m.Orb(Vector3.zero,Vector3.one*.106f,suit);
                m.Orb(new(0,-.19f,0),new(.096f,.214f,.101f),Ivory);
                m.Orb(new(0,-.39f,-.046f),new(.116f,.112f,.191f),suit);
                m.Box(new(0,-.465f,-.05f),new(.19f,.023f,.268f),neon);
                bot.shin[j] = m.Finish(bot.leg[j],"Boot",material,new(0,-.405f,0));
            }
            return bot;
        }
    }
}
