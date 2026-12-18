# Video de demostración

`../demo.mp4` y `../demo.gif` salen de esta carpeta. Cada cuadro se dibuja con HTML y CSS 3D sobre capturas reales de la aplicación, así que el video se puede regenerar cuando cambie la interfaz.

| Archivo | Qué contiene |
|---|---|
| `film.html` | El motor: arma la escena 3D y expone `seek(t)`, que dibuja el cuadro del segundo `t` |
| `config.js` | El guion: título, colores, escenas, textos, zonas de zoom y recorrido del cursor |
| `shots/` | Capturas de la aplicación a 1440 × 860 px |
| `render.mjs` | Abre `film.html` en Chrome con Playwright, guarda un PNG por cuadro (30 fps) y arma el MP4 y el GIF con ffmpeg |

## Regenerarlo

Necesitas Google Chrome, Node.js y `ffmpeg` en el PATH.

```bash
cd docs/video
npm install
node render.mjs .
mv demo.mp4 demo.gif ..
```

Para revisar algunos momentos sin renderizar todo, pasa los segundos que quieres ver. Los cuadros quedan en `frames/`:

```bash
node render.mjs . --preview 2,8.5,15
```

Para cambiar un texto o el orden de las escenas, edita `config.js`. Las coordenadas de `focus` y `cursor` están en píxeles de las capturas. Si cambias una pantalla, reemplaza su PNG en `shots/` con el mismo nombre y el mismo tamaño.
