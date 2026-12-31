// The visitor's own system: its button stands out (style.css).
const agent = navigator.userAgent, tablet = /Macintosh/.test(agent) && navigator.maxTouchPoints > 1;
document.body.dataset.on = /Android/.test(agent) ? 'android' : tablet || /iPhone|iPad|Mobile/.test(agent) ? 'phone' : /Mac/.test(agent) ? 'mac' : /Windows/.test(agent) ? 'windows' : '';

// Click a face to read about the person.
const faces = document.querySelectorAll('.faces button');
for (const face of faces) face.addEventListener('click', () => {
  for (const f of faces) f.setAttribute('aria-pressed', f === face);
  for (const part of ['name', 'about', 'says']) document.getElementById(part).textContent = face.dataset[part];
});
