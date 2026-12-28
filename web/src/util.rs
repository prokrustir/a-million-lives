//! Random numbers, noise and small helpers. Everything is deterministic from the seed.
pub struct Rng(pub u64);
impl Rng {
    #[inline(always)]
    pub fn next(&mut self) -> u32 {
        // xorshift64*
        // volatile: the generator is reached through several references at once, so its state must not be kept in a register
        let mut x = unsafe { std::ptr::read_volatile(&self.0) };
        x ^= x >> 12; x ^= x << 25; x ^= x >> 27;
        unsafe { std::ptr::write_volatile(&mut self.0, x); }
        (x.wrapping_mul(0x2545F4914F6CDD1D) >> 32) as u32
    }
    #[inline(always)]
    pub fn f(&mut self) -> f32 { (self.next() >> 8) as f32 * (1.0 / 16777216.0) }
    #[inline(always)]
    pub fn below(&mut self, n: u32) -> u32 { ((self.next() as u64 * n as u64) >> 32) as u32 }
    #[inline(always)]
    pub fn chance(&mut self, p: f32) -> bool { self.f() < p }
    pub fn range(&mut self, a: f32, b: f32) -> f32 { a + (b - a) * self.f() }
    /// roughly normal, mean 0, sd 1
    pub fn gauss(&mut self) -> f32 { (self.f() + self.f() + self.f() + self.f() - 2.0) * 1.732 }
    /// round to an integer, up or down at random so that the average is exact
    pub fn round(&mut self, x: f32) -> u32 { let b = x.max(0.0); let i = b as u32; i + (self.f() < b - i as f32) as u32 }
}
#[inline(always)]
pub fn hash(mut x: u32) -> u32 {
    x ^= x >> 16; x = x.wrapping_mul(0x7feb352d);
    x ^= x >> 15; x = x.wrapping_mul(0x846ca68b);
    x ^ (x >> 16)
}
pub fn hash2(a: u32, b: u32) -> u32 { hash(a ^ hash(b.wrapping_add(0x9e3779b9))) }
fn grad(h: u32, x: f32, y: f32) -> f32 {
    match h & 7 { 0 => x + y, 1 => x - y, 2 => -x + y, 3 => -x - y, 4 => 1.414 * x, 5 => -1.414 * x, 6 => 1.414 * y, _ => -1.414 * y }
}
pub fn noise(seed: u32, x: f32, y: f32) -> f32 {
    let (xf, yf) = (x.floor(), y.floor());
    let (xi, yi) = (xf as i32, yf as i32);
    let (fx, fy) = (x - xf, y - yf);
    let s = |t: f32| t * t * t * (t * (t * 6.0 - 15.0) + 10.0);
    let g = |i: i32, j: i32| grad(hash2(seed ^ (i as u32).wrapping_mul(0x1f1f1f1f), j as u32), fx - (i - xi) as f32, fy - (j - yi) as f32);
    let (u, v) = (s(fx), s(fy));
    let a = g(xi, yi) * (1.0 - u) + g(xi + 1, yi) * u;
    let b = g(xi, yi + 1) * (1.0 - u) + g(xi + 1, yi + 1) * u;
    a * (1.0 - v) + b * v
}
pub fn fbm(seed: u32, mut x: f32, mut y: f32, oct: u32) -> f32 {
    let (mut a, mut s) = (0.5, 0.0);
    for o in 0..oct { s += a * noise(seed.wrapping_add(o * 131), x, y); x = x * 2.03 + 11.3; y = y * 2.03 + 7.7; a *= 0.5; }
    s
}
/// Money is kept in 16 bits: 5 bits of exponent, 11 bits of mantissa (0.1% precision).
#[inline(always)]
pub fn enc(v: f32) -> u16 {
    if v < 1.0 { return 0; }
    let v = if v > 2.0e9 { 2.0e9 } else { v };
    let mut m = v as u32; let mut e = 0u32;
    let lz = m.leading_zeros();
    if lz < 21 { e = 21 - lz; m >>= e; }
    ((e << 11) | m) as u16
}
#[inline(always)]
pub fn dec(w: u16) -> f32 { (((w & 2047) as u64) << (w >> 11)) as f32 }
