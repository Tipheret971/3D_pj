using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// URP 호환 파티클·트레일·이펙트용 공용 재질과 프로시저럴 텍스처를 지연 생성해 캐싱한다.
    /// 외부 텍스처 에셋 없이 어느 씬에서나 일관된 다크판타지 톤을 유지한다(05 12.10).
    /// </summary>
    public static class VfxAssets
    {
        static Material glowAddMat;
        static Material sparkAddMat;
        static Material ringAddMat;
        static Material trailAddMat;
        static Material slashMeshMat;
        static Material barrierMat;
        static Material smokeAlphaMat;
        static Material chunkOpaqueMat;
        static Material trailAlphaMat;
        static Material beamAddMat;

        static Texture2D glowTex;
        static Texture2D sparkTex;
        static Texture2D ringTex;
        static Texture2D trailTex;
        static Texture2D smokeTex;
        static Texture2D beamTex;

        static Mesh crescentMesh;
        static Mesh thrustMesh;
        static Mesh chunkMesh;

        public static Material GlowAdditive => glowAddMat != null ? glowAddMat : (glowAddMat = MakeParticleMat("Vfx_GlowAdd", GetGlowTex(), true));
        public static Material SparkAdditive => sparkAddMat != null ? sparkAddMat : (sparkAddMat = MakeParticleMat("Vfx_SparkAdd", GetSparkTex(), true));
        public static Material RingAdditive => ringAddMat != null ? ringAddMat : (ringAddMat = MakeParticleMat("Vfx_RingAdd", GetRingTex(), true));
        public static Material TrailAdditive => trailAddMat != null ? trailAddMat : (trailAddMat = MakeParticleMat("Vfx_TrailAdd", GetTrailTex(), true));
        public static Material SlashMeshAdditive => slashMeshMat != null ? slashMeshMat : (slashMeshMat = MakeParticleMat("Vfx_SlashMesh", GetTrailTex(), true));
        public static Material BarrierAdditive => barrierMat != null ? barrierMat : (barrierMat = MakeBarrierMat());
        public static Material SmokeAlpha => smokeAlphaMat != null ? smokeAlphaMat : (smokeAlphaMat = MakeParticleMat("Vfx_SmokeAlpha", GetSmokeTex(), false));
        public static Material ChunkOpaque => chunkOpaqueMat != null ? chunkOpaqueMat : (chunkOpaqueMat = MakeChunkMat());
        /// <summary>검 궤적 그림자(검은 기운) 리본용 알파 블렌드 재질. 가산 재질과 달리 화면을 어둡게 덮을 수 있다.</summary>
        public static Material TrailAlpha => trailAlphaMat != null ? trailAlphaMat : (trailAlphaMat = MakeParticleMat("Vfx_TrailAlpha", GetTrailTex(), false));
        /// <summary>레이저·빛 기둥용 가산 재질 (U 방향 가운데가 밝고 V 방향 양 끝이 사라짐).</summary>
        public static Material BeamAdditive => beamAddMat != null ? beamAddMat : (beamAddMat = MakeParticleMat("Vfx_BeamAdd", GetBeamTex(), true));

        /// <summary>1·2타 검기 및 일격 검광용 초승달 아크 메시 (로컬 X: 너비 1, Z: 전방 볼록, Y: 얇음).</summary>
        public static Mesh CrescentMesh => crescentMesh != null ? crescentMesh : (crescentMesh = BuildCrescentMesh(20));

        /// <summary>3타 찌르기 검기용 날카로운 에너지 창 메시 (로컬 +Z가 뾰족한 앞쪽, 지름 약 1).</summary>
        public static Mesh ThrustMesh => thrustMesh != null ? thrustMesh : (thrustMesh = BuildThrustMesh(12));

        /// <summary>살점·자갈 파편용 불규칙 다면체 메시 (지름 약 1).</summary>
        public static Mesh ChunkMesh => chunkMesh != null ? chunkMesh : (chunkMesh = BuildChunkMesh());

        static Material MakeParticleMat(string name, Texture2D tex, bool additive)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (s == null) s = Shader.Find("Particles/Standard Unlit");
            if (s == null) s = Shader.Find("Sprites/Default");

            var mat = new Material(s) { name = name + " (runtime)" };
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);

            // URP Particles/Unlit 투명 + 가산(Additive) 블렌드 설정
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", additive ? 2f : 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f); // 양면 렌더링
            if (mat.HasProperty("_ColorMode")) mat.SetFloat("_ColorMode", 0f); // Multiply (정점 색 반영)

            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            if (additive) mat.EnableKeyword("_BLENDMODE_ADD");
            mat.renderQueue = 3100;
            return mat;
        }

        /// <summary>보스 페이즈 전환 보호막 등 반투명 마력 구체용 재질.</summary>
        static Material MakeBarrierMat()
        {
            Shader s = Shader.Find("Universal Render Pipeline/Unlit");
            if (s == null) s = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (s == null) s = Shader.Find("Sprites/Default");

            var mat = new Material(s) { name = "Vfx_Barrier (runtime)" };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.65f, 0.35f, 1f, 0.24f));
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", new Color(0.65f, 0.35f, 1f, 0.24f));
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 2f); // Backface cull로 겹침 얼룩 방지
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = 3050;
            return mat;
        }

        /// <summary>살점·자갈 3D 파편 파티클용 불투명 정점색 재질.</summary>
        static Material MakeChunkMat()
        {
            Shader s = Shader.Find("Universal Render Pipeline/Particles/Lit");
            if (s == null) s = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (s == null) s = Shader.Find("Sprites/Default");

            var mat = new Material(s) { name = "Vfx_ChunkOpaque (runtime)" };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 0f); // Opaque
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.25f);
            if (mat.HasProperty("_ColorMode")) mat.SetFloat("_ColorMode", 0f);
            return mat;
        }

        /// <summary>뭉게뭉게한 연기·화염 구름용 소프트 노이즈 텍스처.</summary>
        static Texture2D GetSmokeTex()
        {
            if (smokeTex != null) return smokeTex;
            const int size = 64;
            smokeTex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Vfx_SmokeTex",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float n = Mathf.PerlinNoise(x * 0.14f + 3.1f, y * 0.14f + 7.4f) * 0.65f
                            + Mathf.PerlinNoise(x * 0.28f + 11.2f, y * 0.28f + 2.7f) * 0.35f;
                    float falloff = Mathf.Clamp01(1f - r * (0.95f + (0.5f - n) * 0.35f));
                    float alpha = Mathf.SmoothStep(0f, 1f, falloff) * Mathf.Lerp(0.65f, 1f, n);
                    float shade = Mathf.Lerp(0.75f, 1f, n);
                    smokeTex.SetPixel(x, y, new Color(shade, shade, shade, alpha));
                }
            }
            smokeTex.Apply(false, true);
            return smokeTex;
        }

        /// <summary>빛 기둥 텍스처: U 가운데 선명한 코어 + 부드러운 외곽, V 양 끝(0·1)에서 살짝 사라짐.</summary>
        static Texture2D GetBeamTex()
        {
            if (beamTex != null) return beamTex;
            const int size = 64;
            beamTex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Vfx_BeamTex",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            for (int y = 0; y < size; y++)
            {
                float v = y / (float)(size - 1);
                float ends = Mathf.Clamp01(Mathf.Min(v, 1f - v) * 8f);
                for (int x = 0; x < size; x++)
                {
                    float u = Mathf.Abs(x / (float)(size - 1) - 0.5f) * 2f;   // 0 = 가운데, 1 = 가장자리
                    float body = Mathf.Pow(Mathf.Clamp01(1f - u), 2.2f);
                    float core = Mathf.Pow(Mathf.Clamp01(1f - u * 3.5f), 1.5f);
                    float alpha = Mathf.Clamp01((body * 0.7f + core * 0.6f) * ends);
                    beamTex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            beamTex.Apply(false, true);
            return beamTex;
        }

        /// <summary>살점·자갈 파편용 불규칙 8면체(로우폴리 덩어리) 메시.</summary>
        static Mesh BuildChunkMesh()
        {
            var mesh = new Mesh { name = "Vfx_ChunkMesh" };
            var verts = new[]
            {
                new Vector3( 0.05f,  0.52f,  0.02f),
                new Vector3( 0.48f,  0.06f,  0.14f),
                new Vector3(-0.08f, -0.04f,  0.46f),
                new Vector3(-0.50f,  0.08f, -0.06f),
                new Vector3( 0.04f, -0.02f, -0.48f),
                new Vector3(-0.06f, -0.46f,  0.04f),
            };
            var tris = new[]
            {
                0, 1, 2,  0, 2, 3,  0, 3, 4,  0, 4, 1,
                5, 2, 1,  5, 3, 2,  5, 4, 3,  5, 1, 4
            };
            // 각 면이 각져 보이도록 정점을 분리(플랫 셰이딩)
            var flatVerts = new Vector3[tris.Length];
            var flatTris = new int[tris.Length];
            for (int i = 0; i < tris.Length; i++)
            {
                flatVerts[i] = verts[tris[i]];
                flatTris[i] = i;
            }
            mesh.vertices = flatVerts;
            mesh.triangles = flatTris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>부드럽게 빛나는 원형 글로우 텍스처 (중심이 선명하고 외곽이 깔끔하게 사라짐).</summary>
        static Texture2D GetGlowTex()
        {
            if (glowTex != null) return glowTex;
            const int size = 64;
            glowTex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Vfx_GlowTex",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - r);
                    // 중심 코어는 선명하고 외곽은 부드럽게
                    float v = Mathf.Pow(a, 1.8f);
                    float core = Mathf.Pow(Mathf.Clamp01(1f - r * 2.2f), 2f);
                    float alpha = Mathf.Clamp01(v + core * 0.4f);
                    glowTex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            glowTex.Apply(false, true);
            return glowTex;
        }

        /// <summary>길쭉하고 날카로운 스타일라이즈드 다이아몬드 스파크 텍스처.</summary>
        static Texture2D GetSparkTex()
        {
            if (sparkTex != null) return sparkTex;
            const int size = 64;
            sparkTex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Vfx_SparkTex",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x - half) / half;
                    float dy = Mathf.Abs(y - half) / half;
                    // 십자/다이아몬드 형태의 날카로운 별빛 스파크
                    float diamond = Mathf.Clamp01(1f - (dx * 1.15f + dy * 1.15f));
                    float cross = Mathf.Clamp01(1f - Mathf.Min(dx * 5.5f + dy * 0.9f, dy * 5.5f + dx * 0.9f));
                    float alpha = Mathf.Clamp01(Mathf.Pow(diamond, 1.4f) + Mathf.Pow(cross, 1.8f) * 0.85f);
                    sparkTex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            sparkTex.Apply(false, true);
            return sparkTex;
        }

        /// <summary>선명한 외곽선을 가진 충격파 링 텍스처.</summary>
        static Texture2D GetRingTex()
        {
            if (ringTex != null) return ringTex;
            const int size = 64;
            ringTex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Vfx_RingTex",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    // 반지름 0.78 부근에 선명한 고리
                    float dist = Mathf.Abs(r - 0.78f);
                    float ring = Mathf.Clamp01(1f - dist / 0.18f);
                    float alpha = Mathf.Pow(ring, 1.6f) * (r <= 1f ? 1f : 0f);
                    ringTex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            ringTex.Apply(false, true);
            return ringTex;
        }

        /// <summary>검 궤적·검기용 텍스처 (U: 길이 방향 테이퍼, V: 앞쪽 날이 선명하고 뒤쪽이 부드럽게 사라짐).</summary>
        static Texture2D GetTrailTex()
        {
            if (trailTex != null) return trailTex;
            const int w = 64, h = 64;
            trailTex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "Vfx_TrailTex",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                // V=1 쪽(칼날 외곽)이 날카롭게 밝고 V=0 쪽(안쪽)으로 갈수록 서서히 투명
                float edge = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - v) * 6f));
                float body = Mathf.Pow(v, 1.5f);
                float vy = edge * body;
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)(w - 1);
                    // 양 끝이 뾰족하게 사라지도록 부드러운 감쇠
                    float ux = Mathf.Sin(u * Mathf.PI);
                    float alpha = Mathf.Clamp01(vy * Mathf.Pow(ux, 0.55f));
                    trailTex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            trailTex.Apply(false, true);
            return trailTex;
        }

        /// <summary>
        /// 초승달 형태의 입체 교차(Cross) 검기 메시를 생성한다.
        /// 1) 수평 날(XZ): 앞쪽(+Z)으로 볼록한 초승달
        /// 2) 정면 날(XY): 카메라 정면으로 날아갈 때도 모서리로 얇아지지 않고 선명하게 보이는 수직 아크
        /// </summary>
        static Mesh BuildCrescentMesh(int segments)
        {
            var mesh = new Mesh { name = "Vfx_CrescentMesh" };
            int count = segments + 1;
            // 수평 평면(count*2) + 정면 수직 리본(count*2)
            var verts = new Vector3[count * 4];
            var uvs = new Vector2[count * 4];
            var cols = new Color[count * 4];
            var tris = new int[segments * 12];

            int vOffset2 = count * 2;
            int tOffset2 = segments * 6;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)segments;
                float angle = Mathf.Lerp(-1f, 1f, t); // -1 ~ +1
                float arch = 1f - angle * angle;      // 가운데가 1, 양 끝이 0
                float edgeFade = Mathf.Pow(Mathf.Sin(t * Mathf.PI), 0.6f);

                float x = angle * 0.5f;
                float zFront = Mathf.Lerp(-0.20f, 0.38f, arch);
                float depth = Mathf.Lerp(0.03f, 0.42f, arch);
                float zBack = zFront - depth;

                // 1) 수평 초승달 (XZ 평면)
                int vi = i * 2;
                verts[vi] = new Vector3(x, 0f, zBack);
                verts[vi + 1] = new Vector3(x, 0f, zFront);

                uvs[vi] = new Vector2(t, 0.15f);
                uvs[vi + 1] = new Vector2(t, 0.92f);

                cols[vi] = new Color(1f, 1f, 1f, 0.25f * edgeFade);
                cols[vi + 1] = new Color(1f, 1f, 1f, 1.0f * edgeFade);

                // 2) 정면에서 보이는 수직 아크 날 (XY 평면, 앞쪽 가장자리 zFront를 따라 배치)
                float halfH = Mathf.Lerp(0.01f, 0.16f, arch);
                int vi2 = vOffset2 + i * 2;
                verts[vi2] = new Vector3(x, -halfH, zFront - depth * 0.15f);
                verts[vi2 + 1] = new Vector3(x, halfH, zFront - depth * 0.15f);

                // V=0.85(밝은 코어) 영역을 사용해 정면에서도 선명하게 빛남
                uvs[vi2] = new Vector2(t, 0.72f);
                uvs[vi2 + 1] = new Vector2(t, 0.95f);

                cols[vi2] = new Color(1f, 1f, 1f, 0.95f * edgeFade);
                cols[vi2 + 1] = new Color(1f, 1f, 1f, 0.95f * edgeFade);

                if (i < segments)
                {
                    int ti = i * 6;
                    tris[ti] = vi;
                    tris[ti + 1] = vi + 1;
                    tris[ti + 2] = vi + 3;
                    tris[ti + 3] = vi;
                    tris[ti + 4] = vi + 3;
                    tris[ti + 5] = vi + 2;

                    int ti2 = tOffset2 + i * 6;
                    tris[ti2] = vi2;
                    tris[ti2 + 1] = vi2 + 1;
                    tris[ti2 + 2] = vi2 + 3;
                    tris[ti2 + 3] = vi2;
                    tris[ti2 + 4] = vi2 + 3;
                    tris[ti2 + 5] = vi2 + 2;
                }
            }

            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.colors = cols;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// 3타 찌르기 검기용 날카로운 에너지 창 메시 (원뿔 + 뒤쪽 꼬리).
        /// 앞쪽(+Z)으로 뾰족하게 뻗고, 뒤(-Z)로 갈수록 투명해진다.
        /// </summary>
        static Mesh BuildThrustMesh(int sides)
        {
            var mesh = new Mesh { name = "Vfx_ThrustMesh" };
            var verts = new Vector3[sides + 2];
            var uvs = new Vector2[sides + 2];
            var cols = new Color[sides + 2];
            var tris = new int[sides * 6];

            // 0: 앞쪽 뾰족한 끝, sides+1: 뒤쪽 꼬리 끝
            verts[0] = new Vector3(0f, 0f, 0.85f);
            uvs[0] = new Vector2(0.5f, 1f);
            cols[0] = Color.white;

            verts[sides + 1] = new Vector3(0f, 0f, -0.9f);
            uvs[sides + 1] = new Vector2(0.5f, 0f);
            cols[sides + 1] = new Color(1f, 1f, 1f, 0f);

            for (int i = 0; i < sides; i++)
            {
                float rad = i / (float)sides * Mathf.PI * 2f;
                verts[i + 1] = new Vector3(Mathf.Cos(rad) * 0.36f, Mathf.Sin(rad) * 0.36f, 0.1f);
                uvs[i + 1] = new Vector2(i / (float)sides, 0.7f);
                cols[i + 1] = new Color(1f, 1f, 1f, 0.85f);

                int next = (i + 1) % sides + 1;
                int ti = i * 6;
                // 앞쪽 원뿔
                tris[ti] = 0;
                tris[ti + 1] = next;
                tris[ti + 2] = i + 1;
                // 뒤쪽 테이퍼
                tris[ti + 3] = i + 1;
                tris[ti + 4] = next;
                tris[ti + 5] = sides + 1;
            }

            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.colors = cols;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
