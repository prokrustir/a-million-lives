// The visitor's own system: its button stands out (style.css).
const agent = navigator.userAgent, tablet = /Macintosh/.test(agent) && navigator.maxTouchPoints > 1;
document.body.dataset.on = /Android/.test(agent) ? 'android' : tablet || /iPhone|iPad|Mobile/.test(agent) ? 'phone' : /Mac/.test(agent) ? 'mac' : /Windows/.test(agent) ? 'windows' : '';

// Click a face to read about the person.
const faces = document.querySelectorAll('.faces button');
for (const face of faces) face.addEventListener('click', () => {
  for (const f of faces) f.setAttribute('aria-pressed', f === face);
  for (const part of ['name', 'about', 'says']) document.getElementById(part).textContent = face.dataset[part];
});

// The number and the date of the newest build, as GitHub tells them. Without an answer the line stays away.
fetch('https://api.github.com/repos/prokrustir/a-million-lives/releases/latest').then(r => r.ok ? r.json() : Promise.reject(r.status)).then(({ tag_name, published_at }) => {
  const line = document.getElementById('build'), day = new Date(published_at).toLocaleDateString(document.documentElement.lang === 'pl' ? 'pl' : 'en-GB', { dateStyle: 'long' });
  line.textContent = `Build ${tag_name.replace(/^\D+/, '')}, ${day}`; line.hidden = false;
}).catch(() => {});
