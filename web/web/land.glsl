// The land as it is seen from any height: worked out for each point of the screen from the cells of the world, so that nothing in it ever shows a square.
// Both the page and the Godot game put a few lines of their own before this. `cells` holds height, kind of land and province; `hues` the colours of the provinces.
float speck(ivec2 p) { uint h = uint(p.x) * 374761393u + uint(p.y) * 668265263u; h = (h ^ (h >> 13u)) * 1274126177u; return float((h ^ (h >> 16u)) >> 8u) / 16777216.0; }
float swell(vec2 p) { vec2 i = floor(p), f = p - i; f = f * f * (3.0 - 2.0 * f); ivec2 k = ivec2(i); return mix(mix(speck(k), speck(k + ivec2(1, 0)), f.x), mix(speck(k + ivec2(0, 1)), speck(k + ivec2(1, 1)), f.x), f.y) - 0.5; }
// how much of a detail so many times finer than a cell can still be seen
float seen(float times, float unit) { return clamp(1.6 - unit * times * 1.6, 0.0, 1.0); }
vec4 cell(ivec2 p) { return texelFetch(cells, clamp(p, ivec2(0), ivec2(world) - 1), 0); }

// the height and the way the ground falls, smooth from cell to cell (the weights are those of Mitchell and Netravali)
vec4 soft(float f) { vec4 x = vec4(1.0 + f, f, 1.0 - f, 2.0 - f), y = x * x, z = y * x; vec4 far = (-2.3333333 * z + 12.0 * y - 20.0 * x + 10.6666667) / 6.0, near = (7.0 * z - 12.0 * y + 5.3333333) / 6.0; return vec4(far.x, near.y, near.z, far.w); }
vec4 lean(float f) { vec4 x = vec4(1.0 + f, f, 1.0 - f, 2.0 - f), y = x * x; vec4 far = (-7.0 * y + 24.0 * x - 20.0) / 6.0, near = (21.0 * y - 24.0 * x) / 6.0; return vec4(far.x, near.y, -near.z, -far.w); }
vec3 height(vec2 q) {
	ivec2 k = ivec2(floor(q)); vec2 f = q - floor(q); vec4 a = soft(f.x), b = soft(f.y), da = lean(f.x), db = lean(f.y); vec3 sum = vec3(0.0);
	for (int j = 0; j < 4; j++) { vec4 row = vec4(cell(k + ivec2(-1, j - 1)).r, cell(k + ivec2(0, j - 1)).r, cell(k + ivec2(1, j - 1)).r, cell(k + ivec2(2, j - 1)).r); float r = dot(row, a); sum += vec3(r * b[j], dot(row, da) * b[j], r * db[j]); }
	return sum;
}
// ridges and valleys: each finer set is turned a little and grows only where the one before it stands high, so that valley floors stay smooth
float crag(vec2 q, float unit) { float sum = 0.0, size = 0.58, times = 0.34, keep = 1.0; for (int k = 0; k < 4; k++) { float w = seen(times, unit); if (w <= 0.0) break; q = vec2(q.x * 0.8 + q.y * 0.6, q.y * 0.8 - q.x * 0.6); float n = 1.0 - abs(swell(q * times + float(k) * 17.3)) * 2.0; n *= n; sum += n * size * w * keep; keep = min(1.0, n * 1.7); size *= 0.36; times *= 2.13; } return sum; }

vec3 ground(int b) {
	if (b == 3) return vec3(228.0, 233.0, 236.0); if (b == 4) return vec3(98.0, 134.0, 104.0); if (b == 5) return vec3(116.0, 154.0, 90.0); if (b == 7) return vec3(192.0, 194.0, 124.0); if (b == 8) return vec3(198.0, 186.0, 122.0); if (b == 9) return vec3(230.0, 208.0, 156.0);
	if (b == 10) return vec3(122.0, 152.0, 118.0); if (b == 11) return vec3(162.0, 166.0, 112.0); if (b == 12) return vec3(158.0, 150.0, 138.0); if (b == 13) return vec3(70.0, 124.0, 90.0); if (b == 14) return vec3(124.0, 112.0, 110.0); return vec3(164.0, 188.0, 108.0);
}
vec3 near3(float f) { return vec3(0.5 * (0.5 - f) * (0.5 - f), 0.75 - f * f, 0.5 * (0.5 + f) * (0.5 + f)); }
vec4 hue(int province, int row) { return texelFetch(hues, ivec2(province, row), 0); }

// `at` is a place in cells of the map, and `unit` how many cells one point of the screen is wide
vec3 land(vec2 at, float unit) {
	vec2 q = at - 0.5; vec3 high = height(q); float fall = length(high.yz), h = high.x;
	float bend = min(fall, 0.09); h += (swell(q * 1.9 + 5.0) * 0.55 * seen(1.9, unit) + swell(q * 5.3) * 0.24 * seen(5.3, unit) + swell(q * 14.0) * 0.08 * seen(14.0, unit)) * bend;
	float shore = h / max(fall, 0.022); // in cells: how far inland, or out at sea if below nothing
	vec2 stray = vec2(swell(q * 0.83), swell(q * 0.83 + 91.0)) * 0.75 + vec2(swell(q * 2.7 + 31.0), swell(q * 2.7 + 57.0)) * 0.3 * seen(2.7, unit) + vec2(swell(q * 9.0 + 13.0), swell(q * 9.0 + 77.0)) * 0.07 * seen(9.0, unit);

	// what kind of land lies around, and how much of each; and whose it is
	vec2 w = q + stray; ivec2 mid = ivec2(floor(w + 0.5)); vec2 f = w - vec2(mid); vec3 wx = near3(f.x), wy = near3(f.y);
	vec3 soil = vec3(0.0); float dry = 0.0, lake = 0.0, rock = 0.0, wood = 0.0; int who[9]; int lord[9]; float part[9];
	for (int k = 0; k < 9; k++) {
		int x = k % 3, y = k / 3; vec4 c = cell(mid + ivec2(x - 1, y - 1)); float a = wx[x] * wy[y]; int b = int(c.g + 0.5); part[k] = a; who[k] = int(c.b + 0.5); lord[k] = -1;
		if (b == 2) lake += a; if (b > 2) { soil += ground(b) * a; dry += a; if (b == 12) rock += a; if (b == 11) rock += a * 0.35; if (b == 4 || b == 5 || b == 13) wood += a; }
		if (who[k] < 60000) lord[k] = int(hue(who[k], 3).r * 255.0 + 0.5); else part[k] = 0.0;
	}
	soil = dry > 0.02 ? soil / dry : ground(6); if (dry > 0.02) { rock /= dry; wood /= dry; }

	// the water
	float deep = clamp(1.0 + h * 3.4, 0.0, 1.0); vec3 sea = vec3(26.0, 66.0, 138.0) + deep * deep * vec3(58.0, 82.0, 62.0); sea += (swell(q * vec2(0.5, 1.6)) * 5.0 + swell(q * vec2(2.2, 7.0)) * 5.0 * seen(7.0, unit)) * (0.4 + deep);
	float surf = max(0.16, 1.5 * unit); sea = mix(sea, vec3(122.0, 178.0, 208.0), smoothstep(-surf * 4.5, 0.0, shore) * 0.45); sea = mix(sea, vec3(226.0, 236.0, 236.0), smoothstep(-surf * 1.25, -surf * 0.35, shore) * 0.85);

	// the land: its colour, sand by the water, snow on the heights, and light from the north-west
	vec3 c = soil; c = mix(c, vec3(230.0, 214.0, 164.0), (1.0 - smoothstep(0.0, 0.3 + 0.2 * swell(q * 3.1), shore)) * 0.75 * step(0.0, shore) * (1.0 - rock));
	vec2 slope = high.yz; float up = h, r0 = 0.0;
	if (rock > 0.02) { float e = max(0.05, unit * 0.9); r0 = crag(w, unit); slope = slope * (1.0 - rock * 0.4) + vec2(crag(w + vec2(e, 0.0), unit) - r0, crag(w + vec2(0.0, e), unit) - r0) / e * 0.24 * rock; c = mix(c, mix(vec3(128.0, 126.0, 104.0), vec3(176.0, 168.0, 158.0), smoothstep(0.1, 0.6, r0)), rock * 0.8); up = h - 0.47 + (r0 - 0.3) * 1.5 * rock; }
	float light = (slope.x + slope.y) * -1.5; light = light / (1.0 + abs(light) * 1.9); // steep ground is brighter or darker, but never black
	float snow = smoothstep(0.55, 1.15, up + light * 0.35) * 0.85 * rock; c = mix(c, vec3(243.0, 245.0, 249.0), snow);
	c *= 1.0 + light * (light < 0.0 ? 1.15 : 0.62); c += swell(q * 0.21 + 40.0) * 15.0 + swell(q * 6.0) * 5.0 * seen(6.0, unit) + swell(q * 17.0) * 4.0 * seen(17.0, unit);
	if (wood > 0.02) { float crowns = swell(q * 2.3 + 9.0) * 0.6 * seen(2.3, unit) + swell(q * 6.1 + 23.0) * 0.6 * seen(6.1, unit); c *= 1.0 + crowns * 0.26 * wood; }

	// whose land it is: first which crown is strongest here, then which of its provinces
	int crown = -1, mine = -1; float most = 0.0, next = 0.0;
	for (int k = 0; k < 9; k++) { if (lord[k] < 0) continue; float sum = 0.0; for (int n = 0; n < 9; n++) if (lord[n] == lord[k]) sum += part[n]; if (lord[k] == crown) continue; if (sum > most) { next = most; most = sum; crown = lord[k]; } else if (sum > next) next = sum; }
	float border = most > 0.0 ? (most - next) / (most + next) / 1.7 : 9.0; if (next <= 0.0) border = 9.0; most = 0.0; next = 0.0;
	for (int k = 0; k < 9; k++) { if (lord[k] < 0 || lord[k] != crown || who[k] == mine) continue; float sum = 0.0; for (int n = 0; n < 9; n++) if (who[n] == who[k]) sum += part[n]; if (sum > most) { next = most; most = sum; mine = who[k]; } else if (sum > next) next = sum; }
	float parish = next > 0.0 ? (most - next) / (most + next) / 1.7 : 9.0;
	if (mine >= 0) {
		vec4 fill = hue(mine, 0), held = hue(mine, 2), edge = hue(mine, 1); float calm = mix(max(0.76, wash), wash, smoothstep(7.0, 34.0, 1.0 / unit)); calm += (1.0 - calm) * 0.8 * (1.0 - smoothstep(0.0, 0.42, border));
		c = mix(c, fill.rgb * 255.0, fill.a * calm * (1.0 - 0.72 * snow)); if (held.a > 0.0) { float s = abs(fract((at.x + at.y) / unit / 15.0) - 0.5) * 15.0; c = mix(c, held.rgb * 255.0, held.a * smoothstep(3.6, 4.6, s) * 0.9); }
		float thin = max(0.55 * unit, 0.012); c = mix(c, vec3(24.0, 20.0, 34.0), (1.0 - smoothstep(thin, thin + unit, parish)) * 0.36);
		float wide = max(1.25 * unit, 0.03); c = mix(c, edge.rgb * 255.0, (1.0 - smoothstep(wide, wide + unit, border)) * 0.92);
	}

	// lakes lie over the land, and the sea ends where the land begins
	float bank = (lake - 0.4) / 1.5; vec3 fresh = mix(vec3(120.0, 172.0, 204.0), vec3(66.0, 118.0, 180.0), smoothstep(0.0, 0.16, bank)); if (lake > 0.02) { c = mix(c, vec3(214.0, 222.0, 208.0), (1.0 - smoothstep(0.0, max(0.07, 1.3 * unit), -bank)) * 0.6); c = mix(c, fresh, clamp(bank / unit + 0.5, 0.0, 1.0)); }
	return clamp(mix(sea, c, clamp(shore / unit + 0.5, 0.0, 1.0)), 0.0, 255.0) / 255.0;
}
