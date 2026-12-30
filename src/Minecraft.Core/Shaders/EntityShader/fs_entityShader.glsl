#version 400 core
layout (location = 0) out vec4 fragmentColor;
layout (location = 1) out vec4 normalDepthColor;

in vec2 uv;
in float illumination;
in vec3 position;
in vec3 worldPosition;
in vec3 normal;

uniform sampler2D skinTexture;

uniform vec3 cameraPosition;
uniform vec3 fogColor;
uniform float fogStart;
uniform float fogEnd;

uniform float hurtFlash;

uniform vec3 sunColor;
uniform vec3 ambientColor;
uniform vec3 blockLight;
uniform float sunlight;

const vec3 hurtColor = vec3(1.0, 0.0, 0.0);

// A mob is never quite as dark as the ground behind it, so what is coming in the night can still be made out.
const float minimumLight = 0.17;

float fogFactorAt(vec3 fragmentWorldPosition)
{
	float distanceFromCamera = length(fragmentWorldPosition.xz - cameraPosition.xz);
	return smoothstep(fogStart, fogEnd, distanceFromCamera);
}

// The same shares of the light the sides of a block get, blended for a limb that is swung part way between them.
float faceBrightness(vec3 direction)
{
	vec3 share = direction * direction;
	return dot(share, vec3(0.70, direction.y > 0.0 ? 1.0 : 0.56, 0.84));
}

void main()
{
   vec4 albedo = texture(skinTexture, uv);

   if(albedo.a < 0.5)
   {
		discard;
   }

   vec3 light = (blockLight + sunColor * sunlight) * (1.0 - ambientColor) + ambientColor;
   light = max(light, vec3(minimumLight));
   fragmentColor = vec4(albedo.rgb * light * illumination * faceBrightness(normalize(normal)), 1.0);

   fragmentColor.rgb = mix(fragmentColor.rgb, hurtColor, hurtFlash);
   fragmentColor.rgb = mix(fragmentColor.rgb, fogColor, fogFactorAt(worldPosition));

   normalDepthColor = vec4(normal, 1.0);
}
