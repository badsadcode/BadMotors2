namespace BadMotors.Rendering;

internal static class Shaders
{
    public const string Vertex = """
        layout(location=0) in vec3 aPosition; layout(location=1) in vec3 aNormal; layout(location=2) in vec2 aUv;
        uniform mat4 uViewProjection; uniform mat4 uModel;
        out vec3 vWorld; out vec3 vNormal; out vec2 vUv;
        void main() {
            vec4 world = uModel * vec4(aPosition, 1.0);
            vWorld = world.xyz; vNormal = mat3(uModel) * aNormal; vUv = aUv;
            gl_Position = uViewProjection * world;
        }
        """;

    private const string Common = """
        in vec3 vWorld; in vec3 vNormal;
        uniform highp sampler2DShadow uShadow; uniform mat4 uLight; uniform vec3 uSun; uniform vec3 uEye; uniform float uTexel;
        out vec4 oColor;
        float shadow(vec3 at, vec3 n) {
            vec3 s = (uLight * vec4(at + n * uTexel * 2.0, 1.0)).xyz * 0.5 + 0.5;
            if (any(lessThan(s, vec3(0.0))) || any(greaterThan(s, vec3(1.0)))) return 1.0;
            vec2 px = 1.6 / vec2(textureSize(uShadow, 0));
            float sum = 0.0;
            for (int y = -2; y <= 2; y++) for (int x = -2; x <= 2; x++) sum += texture(uShadow, vec3(s.xy + vec2(x, y) * px, s.z - 0.0008));
            return sum / 25.0;
        }
        """;

    public const string Car = Common + """

        uniform int uMode; uniform vec3 uColour; uniform float uMetal; uniform float uRough; uniform float uOpacity; uniform float uCoat;
        in vec2 vUv; uniform bool uPainted; uniform sampler2D uPaint; uniform sampler2D uFinish; // lacquer, roughness, metal
        // A studio: grey floor, bright ceiling, and two long lamps for shiny things to reflect.
        vec3 room(vec3 ray, float rough) {
            float soft = 0.02 + rough * 0.5;
            vec3 c = mix(vec3(0.13, 0.13, 0.135), vec3(0.40, 0.45, 0.52), smoothstep(-0.04 - soft, 0.05 + soft, ray.y));
            c = mix(c, vec3(0.62, 0.68, 0.76), smoothstep(0.1, 0.9, ray.y));
            float lamp = smoothstep(0.62 - soft, 0.66 + soft, ray.y) * (1.0 - smoothstep(0.84 - soft, 0.88 + soft, ray.y));
            return c + vec3(0.8, 0.79, 0.75) * lamp;
        }
        float shine(vec3 n, vec3 h, float nl, float nv, float rough) {
            float a = max(rough * rough, 0.004), a2 = a * a, nh = max(dot(n, h), 0.0), q = nh * nh * (a2 - 1.0) + 1.0;
            return min(a2 / (3.1416 * q * q) * 0.25 / mix(max(nl, 0.1) * nv + 0.05, 1.0, a), 10.0);
        }
        void main() {
            if (uMode == 1) { oColor = vec4(uColour, 1.0); return; }
            vec3 n = normalize(vNormal), view = normalize(uEye - vWorld), h = normalize(view + uSun);
            bool clay = uMode == 2;
            vec3 base = clay ? vec3(0.45) : uColour;
            float metal = clay ? 0.0 : uMetal, rough = clay ? 0.8 : uRough, coat = clay ? -1.0 : uCoat, lacquer = 1.0;
            if (uPainted && !clay) {
                vec3 finish = texture(uFinish, vUv).rgb;
                base = texture(uPaint, vUv).rgb; lacquer = finish.r; rough = finish.g; metal = finish.b;
            }
            float nv = max(dot(n, view), 0.02), nl = max(dot(n, uSun), 0.0), edge = pow(1.0 - nv, 5.0);
            vec3 sun = vec3(1.55, 1.48, 1.36) * nl * shadow(vWorld, n), ray = reflect(-view, n);
            vec3 f0 = mix(vec3(0.04), base, metal), fresnel = f0 + (max(vec3(1.0 - rough), f0) - f0) * edge;
            vec3 ambient = mix(vec3(0.24, 0.235, 0.23), vec3(0.62, 0.67, 0.74), n.y * 0.5 + 0.5) * 0.62;
            vec3 light = base * (1.0 - metal) * (ambient + sun);
            light += shine(n, h, nl, nv, rough) * f0 * sun + room(ray, rough) * fresnel * (1.0 - rough * 0.65);
            if (coat >= 0.0) {
                float f = (0.04 + 0.96 * edge) * lacquer;
                light = light * (1.0 - f) + shine(n, h, nl, nv, coat) * 0.04 * lacquer * sun + room(ray, coat) * f;
            }
            light = (light * (2.51 * light + 0.03)) / (light * (2.43 * light + 0.59) + 0.14);
            // Glass stays see-through, but not where it mirrors.
            float opacity = clay ? 1.0 : mix(uOpacity, 1.0, uOpacity < 1.0 ? edge : 0.0);
            oColor = vec4(pow(clamp(light, 0.0, 1.0), vec3(1.0 / 2.2)), opacity);
        }
        """;

    public const string Depth = "void main() {}";

    /// <summary>A soft grey ground that only shows shadows, or water that lets the hull shine through.</summary>
    public const string Ground = Common + """

        uniform vec3 uBackground; uniform vec3 uCentre; uniform float uReach; uniform bool uWater;
        void main() {
            vec3 base = pow(uBackground, vec3(2.2));
            float lit = shadow(vWorld, vec3(0.0, 1.0, 0.0)), fade = 1.0 - smoothstep(0.4, 1.0, distance(vWorld, uCentre) / uReach);
            if (uWater) {
                float edge = pow(1.0 - max(normalize(uEye - vWorld).y, 0.0), 4.0);
                vec3 water = mix(vec3(0.02, 0.075, 0.095), vec3(0.22, 0.28, 0.32), edge) * mix(0.55, 1.0, lit);
                oColor = vec4(pow(mix(base, water, fade), vec3(1.0 / 2.2)), mix(0.78, 1.0, edge));
                return;
            }
            oColor = vec4(pow(base * mix(1.0, mix(0.3, 1.0, lit), fade), vec3(1.0 / 2.2)), 1.0);
        }
        """;
}
