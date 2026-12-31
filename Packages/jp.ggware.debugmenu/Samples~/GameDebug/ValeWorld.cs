using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ggw.DebugMenu.Samples
{
    // All scenery is generated locally so the sample needs no models, textures or pipeline assets.
    internal sealed class ValeWorld : IDisposable
    {
        internal static readonly string[] EnemyNames =
            { "Moss Slime", "Ember Slime", "Frost Slime", "Royal Slime", "Honey Slime" };
        private static readonly int[] EnemyColors = { 0x7ee740, 0xff5030, 0x29deff, 0xc875ff, 0xffbd20 };
        private readonly List<Mesh> _meshes = new();
        private readonly Material _material;
        private readonly MaterialPropertyBlock _properties = new();
        private readonly Transform _root, _hero, _body, _sword, _staff, _shield, _halo, _rain;
        private readonly Renderer _cape;
        private readonly Transform[] _enemies = new Transform[4];
        private readonly System.Random _random = new(413);
        private float _time, _step;
        private bool _alive;
        internal int EnemyCount { get; private set; }

        internal ValeWorld(Transform parent, Shader shader)
        {
            _material = new Material(shader);
            _root = Group("Ember Vale", parent);
            Landscape();
            Gate();

            _hero = Group("Knight", _root);
            _body = Group("Armor", _hero);
            Armor();
            var cloth = new ValeMesh();
            cloth.Ring(new(0, .23f, .25f), .63f, .34f, .96f, 0xffffff, 8, .45f);
            cloth.Ring(new(0, 1.02f, 0), .43f, .41f, .16f, 0xffffff);
            cloth.Box(new(.08f, 1.87f, 0), new(.16f,.34f,.17f), 0xffffff, -30);
            cloth.Box(new(.24f, 1.99f, .06f), new(.32f,.16f,.16f), 0xffffff, -10);
            _cape = Part("Cape", cloth, _body).GetComponent<Renderer>();
            _sword = Weapon(false);
            _staff = Weapon(true);
            _shield = Shield();
            var halo = new ValeMesh();
            for (int i = 0; i < 12; i++)
            {
                float t = i * Mathf.PI / 6;
                halo.Box(new(.85f * Mathf.Cos(t), .16f, .85f * Mathf.Sin(t)),
                    new(.09f,.09f,.09f), 0xffed51, 45, 150);
            }
            _halo = Part("Invincible", halo, _hero);

            for (int i = 0; i < _enemies.Length; i++)
            {
                var enemy = Group("Slime", _root);
                enemy.localPosition = i switch
                {
                    0 => new(-1.5f, 0, .8f),
                    1 => new(4, 0, .4f),
                    2 => new(.2f, 0, 3.3f),
                    _ => new(3.3f, 0, 3.6f)
                };
                var slime = new ValeMesh();
                slime.Stone(Vector3.zero, .74f, 0xffffff);
                slime.Stone(new(-.22f,.66f,-.21f), .11f, 0xffffff);
                for (int side = -1; side <= 1; side += 2)
                    slime.Box(new(.19f*side,.41f,-.57f), new(.09f,.19f,.08f), 0x192135, 0, 150);
                Part("Body", slime, enemy);
                var shadow = new ValeMesh();
                shadow.Ring(new(.08f,.019f,0),.76f,.76f,.002f,i < 2 ? 0x558944 : 0x986737,10,.67f);
                Part("Shadow", shadow, enemy);
                _enemies[i] = enemy;
            }

            var rain = new ValeMesh();
            for (int i = 0; i < 570; i++)
                rain.Box(new(Range(-11,11),Range(0,12),Range(-4,15)),new(.01f,.32f,.01f),0x9fc5d8,-13,150);
            _rain = Part("Rain", rain, _root);
        }

        internal void Reset()
        {
            ClearEnemies();
            _time = _step = 0;
        }

        internal void ClearEnemies() => EnemyCount = 0;

        internal void Spawn(int type)
        {
            if (EnemyCount == _enemies.Length)
            {
                DebugMenuSystem.ShowAlert("Encounter full", "Clear enemies before spawning another group.");
                return;
            }
            int rgb = EnemyColors[type];
            Dye(_enemies[EnemyCount++].GetChild(0).GetComponent<Renderer>(),
                new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255));
        }

        private void Dye(Renderer renderer, Color color)
        {
            _properties.SetVector("_Dye", color * color.a);
            renderer.SetPropertyBlock(_properties);
        }

        internal void SetEnvironment(float hour, Color tint, int weather, bool fog)
        {
            float azimuth = (hour - 12) * Mathf.PI / 12;
            float day = Mathf.SmoothStep(0, 1, Mathf.Clamp01(Mathf.Cos(azimuth) + .2f));
            float clouds = weather * .5f;
            _material.SetVector("_Sun", new Vector4(-Mathf.Sin(azimuth), .8f, -.42f, day * (1 - .7f * clouds)));
            _material.SetVector("_LightTint", tint * tint.a);
            _material.SetVector("_Climate", new Vector4(day, fog ? .085f : .015f, clouds, _time));
            _rain.gameObject.SetActive(weather == 2);
        }

        internal void SetHero(bool visible, bool alive, int weapon, bool shield, Color cape, bool invincible)
        {
            _alive = alive;
            _hero.gameObject.SetActive(visible);
            _sword.gameObject.SetActive(weapon == 0);
            _staff.gameObject.SetActive(weapon == 1);
            _shield.gameObject.SetActive(shield);
            _halo.gameObject.SetActive(invincible);
            Dye(_cape, cape);
        }

        internal void Animate(float dt, float speed, bool battle, float size)
        {
            _time += dt;
            if (_alive) _step += dt * speed * .35f;
            float x = Mathf.Sin(_step);
            _hero.localPosition = new(1.1f + .72f*x, 0, .16f*x);
            _body.localPosition = Vector3.up * (_alive ? .055f * Mathf.Abs(Mathf.Sin(_step * 4)) : .36f);
            _body.localRotation = Quaternion.Euler(0, 15 - 25 * Mathf.Cos(_step), _alive ? 0 : 90);
            _halo.localRotation = Quaternion.Euler(0, _time * 50, 0);
            _rain.localPosition = new(0, -Mathf.Repeat(_time * 8, 4), 0);
            for (int i = 0; i < _enemies.Length; i++)
            {
                var enemy = _enemies[i];
                enemy.gameObject.SetActive(battle && i < EnemyCount);
                float hop = Mathf.Max(0, Mathf.Sin(_time * 4 + i * 2));
                enemy.GetChild(0).localPosition = Vector3.up * (.45f * hop);
                enemy.localScale = size * new Vector3(1, .91f + .22f * hop, 1);
            }
        }

        private static Transform Group(string name, Transform parent)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false);
            return node;
        }

        private Transform Part(string name, ValeMesh data, Transform parent)
        {
            var node = Group(name, parent);
            var mesh = data.Build(name);
            _meshes.Add(mesh);
            node.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            node.gameObject.AddComponent<MeshRenderer>().sharedMaterial = _material;
            return node;
        }

        public void Dispose()
        {
            Object.Destroy(_root.gameObject);
            foreach (var mesh in _meshes) Object.Destroy(mesh);
            Object.Destroy(_material);
        }

        private void Armor()
        {
            var m = new ValeMesh();
            for (int side = -1; side <= 1; side += 2)
            {
                float x = .19f * side;
                m.Box(new(x,.16f,-.04f), new(.29f,.32f,.43f), 0x492b2a);
                m.Box(new(x,.38f,0), new(.25f,.24f,.3f), 0x364668);
                m.Stone(new(x * 2,.85f,0), .215f, 0xc7d8e0);
                m.Box(new(x * 2.5f,.7f,-.15f), new(.2f,.24f,.27f), 0x6f3821);
            }
            m.Ring(new(0,.43f,0), .4f,.32f,.62f,0x1962c6);
            m.Ring(new(0,.58f,0), .39f,.39f,.11f,0x593422);
            m.Box(new(0,.64f,-.38f), new(.19f,.15f,.05f), 0xffb628);
            m.Ring(new(0,1.17f,0), .4f,.42f,.46f,0xd4e5ec);
            m.Ring(new(0,1.63f,0), .42f,.22f,.18f,0xe4f3f9);
            m.Box(new(0,1.41f,-.34f),new(.68f,.22f,.19f),0x101b33);
            m.Box(new(0,1.58f,-.36f),new(.76f,.12f,.21f),0xbdd6ed);
            m.Box(new(0,1.61f,-.48f),new(.13f,.13f,.07f),0xffbe30,45);
            for (int side = -1; side <= 1; side += 2)
                m.Box(new(.15f*side,1.42f,-.44f), new(.052f,.115f,.03f),0xffea7b,0,150);
            Part("Knight", m, _body);
            var shadow = new ValeMesh();
            shadow.Ring(new(.11f,.018f,.06f),.7f,.7f,.003f,0x926038,12,.67f);
            Part("Shadow", shadow, _hero);
        }

        private Transform Weapon(bool staff)
        {
            var m = new ValeMesh();
            if (staff)
            {
                m.Box(Vector3.zero,new(.09f,1.4f,.09f),0x9e571c);
                m.Stone(new(0,.64f,0),.19f,0x45faff);
            }
            else
            {
                m.Box(new(0,.04f,0),new(.08f,.38f,.08f),0x592b25);
                m.Box(new(0,.22f,0),new(.39f,.1f,.14f),0xffb628);
                m.Box(new(0,.61f,0),new(.16f,.7f,.08f),0xe3ffff);
                m.Ring(new(0,.96f,0),.085f,0,.21f,0xe3ffff,4,.5f);
            }
            var weapon = Part(staff ? "Staff" : "Sword", m, _body);
            weapon.localPosition = new(-.52f,.72f,-.23f);
            weapon.localRotation = Quaternion.Euler(0,0,staff ? 10 : 24);
            return weapon;
        }

        private Transform Shield()
        {
            var m = new ValeMesh();
            m.Ring(Vector3.zero,.46f,.46f,.12f,0xffbe39);
            m.Ring(new(0,.12f,0),.37f,.37f,.03f,0x195a94);
            m.Box(new(0,.16f,0),new(.23f,.04f,.23f),0xffdf56);
            var shield = Part("Shield", m, _body);
            shield.localPosition = new(.52f,.75f,-.37f);
            shield.localRotation = Quaternion.Euler(-90,-20,45);
            return shield;
        }

        private float Range(float min, float max) => Mathf.Lerp(min, max, (float)_random.NextDouble());

        private void Landscape()
        {
            var m = new ValeMesh();
            m.Quad(new(-100,-50,60),new(-100,60,60),new(100,60,60),new(100,-50,60),0xffffff,0);
            m.Quad(new(-60,-.7f,-10),new(-60,-.7f,55),new(60,-.7f,55),new(60,-.7f,-10),0x29bbbc,64);
            for (int i = -5; i <= 5; i++)
            {
                float x = i * 8;
                float h = Range(4.6f,10.2f);
                float z = Range(32,43);
                m.Ring(new(x,-2,z),10,2.6f,h*.74f,0x396590,6);
                m.Ring(new(x,h*.74f-2,z),2.6f,0,h*.26f,0xf1f8ff,6);
                m.Ring(new(x+3,-2,26),8,0,Range(4,8),0x337c78,7);
            }
            for (int i = 0; i < 35; i++)
                m.Stone(new(Range(-24,24),-.9f,Range(16,22)),Range(.8f,2.9f),0x28786a);

            m.Ring(new(0,-2,0),11,10,1.93f,0x8e805b,12,1.2f);
            m.Ring(new(0,-.07f,0),10,10,.07f,0x7ac24b,12,1.2f);
            static float Path(float z) => Mathf.Clamp(1.1f + .69f*z - .065f*z*z, -6, 2.5f);
            Vector3 Edge(int side, int z) => new(Path(z) + side*Range(1.54f,2.03f),.008f,z);
            var a = Edge(-1,-6);
            var b = Edge(1,-6);
            for (int z = -5; z <= 10; z++)
            {
                var c = Edge(-1,z);
                var d = Edge(1,z);
                m.Quad(a,c,d,b,0xe8b46e);
                a = c;
                b = d;
            }

            for (int i = 0; i < 45; i++)
            {
                float z = Range(-3,6);
                m.Ring(new(Path(z)+Range(-1.8f,1.8f),.009f,z),Range(.04f,.24f),0,.007f,
                    i%2 == 0 ? 0xffda8f : 0xda9b59,5,.55f);
            }

            for (int i = 0; i < 42; i++)
            {
                float x = Range(-8,8);
                float z = Range(-3,9);
                if (Mathf.Abs(x-Path(z)) < 3.2f || x*x + z*z > 88 || (x > -2 && x < 5 && z < 5)) continue;
                var p = new Vector3(x,0,z);
                m.Ring(p,.95f,.93f,.01f,0x529841,8,.73f);
                m.Stone(p,Range(.42f,1.14f),i%3 == 0 ? 0x859995 : 0x45a346);
                if (i%2 == 0) Pine(m,p,Range(2,5));
            }
            Pine(m,new(-3.9f,0,3.9f),5.2f);
            Pine(m,new(6.6f,0,5),5.6f);
            Pine(m,new(5.8f,0,4),3.5f);
            for (int i = 0; i < 620; i++)
            {
                float z = Range(-4,7);
                float x = Range(-7,7);
                if (Mathf.Abs(x-Path(z)) < 1.9f) continue;
                var p = new Vector3(x,0,z);
                float h = Range(.06f,.25f);
                m.Tri(p+new Vector3(-.07f,0,0),p+new Vector3(.08f,h,0),p+new Vector3(.07f,0,0),
                    i%2 == 0 ? 0x66b33c : 0xc9e953);
                if (i%4 == 0)
                    m.Ring(p+Vector3.up*h*.65f,.035f,.085f,.08f,
                        i%3 == 0 ? 0xff6334 : i%3 == 1 ? 0xffea48 : 0xfffcd9,5);
            }
            Part("Valley", m, _root);
        }

        private static void Pine(ValeMesh m, Vector3 p, float h)
        {
            m.Ring(p+new Vector3(.06f*h,.013f,.12f*h),.32f*h,.32f*h,.002f,0x42854a,10,.72f);
            m.Ring(p,.09f*h,.04f*h,.6f*h,0x673f2c);
            m.Ring(p+Vector3.up*(.18f*h),.29f*h,0,.52f*h,0x106a54,7);
            m.Ring(p+Vector3.up*(.4f*h),.24f*h,0,.46f*h,0x168455,7);
            m.Ring(p+Vector3.up*(.6f*h),.18f*h,0,.4f*h,0x42ac5b,7);
        }

        private void Gate()
        {
            var m = new ValeMesh();
            for (int i = 0; i < 4; i++)
                m.Box(new(0,.07f+i*.11f,i*.44f-1.8f),new(5.8f,.16f,.5f),0xc8ab86);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side*2;
                m.Box(new(x,.36f,0),new(1.38f,.72f,1.5f),0x997b63);
                for (int j = 0; j < 4; j++)
                    m.Box(new(x,1.01f+j*.6f,0),new(1,.58f,1.15f),j%2==0 ? 0xe2c294 : 0xd0ad80);
                m.Box(new(x,3.13f,0),new(1.36f,.32f,1.45f),0xf0cc94);
                m.Box(new(x,3.36f,0),new(1.43f,.15f,1.5f),0x65ad3a);
                m.Box(new(x,2.35f,-.78f),new(.65f,1.65f,.04f),0xd92932);
                m.Tri(new(x-.325f,1.55f,-.8f),new(x+.325f,1.55f,-.8f),new(x,1.12f,-.8f),0xd92932);
                m.Box(new(x,2.25f,-.82f),new(.29f,.29f,.02f),0xffce45,45);
                m.Box(new(x,3.06f,-.82f),new(.97f,.09f,.12f),0xffb02a);
                m.Stone(new(x+side*.85f,0,.15f),.95f,0x777e69);
            }
            for (int i = -4; i <= 4; i++)
            {
                float angle = i * 18;
                float rad = angle*Mathf.Deg2Rad;
                m.Box(new(-1.93f*Mathf.Sin(rad),2.94f+1.93f*Mathf.Cos(rad),0),
                    new(.63f,i == 0 ? 1.16f : .79f,1.13f),i%2 == 0 ? 0xffdeab : 0xe3bc8e,angle);
            }
            m.Box(new(0,4.87f,-.59f),new(.56f,.56f,.13f),0x294656,45);
            m.Box(new(0,4.87f,-.68f),new(.36f,.36f,.12f),0x57fff8,45,150);
            Part("Sun Gate", m, _root).localPosition = new(2.5f,0,8);
        }
    }
}
