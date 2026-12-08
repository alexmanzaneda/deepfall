# Planificación

> **Plan inicial (forecast) hecho el 22/11/2026.** Entrega: **viernes 18/12/2026**.
> No se reescribe: si el plan cambia, se anota en *Cambios de plan* (al final) y en el sprint correspondiente. Así la memoria puede comparar lo previsto con lo real.

## Criterios del plan

Los criterios salen del enunciado:

1. **Primero, un juego completo aunque sea feo.** Si falta lo básico (reglas, objetivo, reiniciar al ganar o perder), la práctica vale 0. Por eso, al final de S2 (06/12) el juego ya ha de poder jugarse de principio a fin.
2. **El feedback se hace junto con cada entidad, no al final.** Interactividad y arte valen 4 puntos, y se penaliza que una entidad "desaparezca sin más" o que el nivel se reinicie de golpe. Cada vez que se hace un enemigo o un ítem, se le pone al menos una partícula y un sonido *placeholder*.
3. **Cada bug resta puntos.** La última semana se reserva para pulir y entregar: **a partir del miércoles 16/12 no entran funcionalidades nuevas**.
4. **La memoria se escribe cada semana.** Vale 2 puntos y tiene requisitos de formato estrictos. Si se deja para el final, no da tiempo.

## Reparto de áreas

- **A – Alex**: jugador (raíl, nave, cámara, disparo, barrel roll, escudo, HUD, ítems, flujo de escenas).
- **B – compañera**: mundo (ambiente, decorado, enemigos, obstáculos, nivel, boss).
- **Compartido**: sonido, *game feel*, memoria y entrega. Cada uno pone las partículas y los sonidos de sus propias entidades.

## Hitos (versiones)

| Versión | Fecha | Qué significa |
|---|---|---|
| `v0.1` Prototipo | dom 29/11 | La nave avanza por el raíl, se mueve, apunta, dispara láser y bombas, y hace barrel roll. Hay un enemigo al que se puede matar |
| `v0.2` Jugable | dom 06/12 | Juego completo en bruto: menú → juego → game over o victoria → menú. Escudo, vidas, HUD, 3 enemigos, 3 ítems y obstáculos |
| `v0.3` Completo | dom 13/12 | Todas las funcionalidades: nivel de 5 min, checkpoints, teclas 0–3, boss, sonido y música |
| `v1.0` Entrega | vie 18/12 | Pulido, build, vídeo, memoria y zip |

## Sprints semanales

### S0 · 17–22 nov · Preparación
- [ ] (A+B) Crear el proyecto Unity 6 con la plantilla Universal 3D en una subcarpeta del repo y comprobar el `.gitignore`
- [ ] (A+B) Montar GitHub Project, milestones S0–S4 y etiquetas
- [ ] (A+B) Tutorial básico de Unity: editor, GameObjects, componentes, prefabs (apuntarlo en la bibliografía)
- [ ] (A) Prototipo del raíl: `Rail` avanza en Z, con la cámara y una nave-cubo como hijos
- [ ] (A) Movimiento WASD de la nave limitado en X/Y (Input System)
- [ ] (B) Dirección de arte: paleta, biomas y lista de criaturas (3 enemigos + boss) con su comportamiento
- [ ] (B) Memoria §2: ficha de Star Fox 64 (año, estudio, publisher, plataformas, ventas, premios, equipo, tecnología, referencias)
- [ ] (A) Memoria: documento base con portada (logos FIB/UPC, profesor tutor), índice automático y estilos

**Comprobación:** al darle a Play, la nave avanza sola y se mueve con WASD sin salirse de los límites.

### S1 · 23–29 nov · Nave y combate → `v0.1`
- [ ] (A) Apuntado con el ratón: la nave rota hacia el cursor, con retícula en pantalla
- [ ] (A) Láser con clic izquierdo (prefab de proyectil que se destruye solo)
- [ ] (A) Bombas con clic derecho (daño en área, número limitado)
- [ ] (A) Barrel roll con invulnerabilidad breve
- [ ] (B) Ambiente submarino: niebla, color de fondo, partículas de burbujas y luz
- [ ] (B) Decorado (rocas, corales): algunos elementos tienen colisión y hacen daño
- [ ] (B) Enemigo 1 (p. ej. medusa que deriva): tiene vida y muere por láser o bomba, con explosión
- [ ] (A+B) Modelos *placeholder* low-poly de la nave y del enemigo 1
- [ ] (A+B) Memoria §3: borradores del diagrama de pantallas y del flowchart

### S2 · 30 nov–6 dic · Reglas del juego → `v0.2`
- [ ] (A) Escudo que baja con el daño. A 0, se pierde una vida y se reinicia el tramo. Sin vidas, game over
- [ ] (A) HUD con escudo, vidas y bombas
- [ ] (A) Escenas de menú, juego y créditos, y volver al menú desde el juego (Esc)
- [ ] (A) Game over y victoria que vuelven al menú: el juego se puede reiniciar
- [ ] (A) Ítems: Supply Ring (recupera escudo), Laser upgrade (se pierde al morir) y un tercero (p. ej. bomba extra)
- [ ] (B) Enemigo 2 (p. ej. erizo-mina o torreta fija que dispara al jugador)
- [ ] (B) Enemigo 3 (p. ej. criatura que persigue o embiste)
- [ ] (B) Los enemigos sueltan ítems al morir
- [ ] (B) Dos obstáculos que hay que esquivar (p. ej. tentáculos que barren el raíl, chorro de lava)
- [ ] (A+B) Memoria §3: descripción del juego e instrucciones

**Comprobación:** se puede jugar una partida corta desde el menú, morir o ganar, y volver a empezar.

### S3 · 7–13 dic · Nivel, boss y sonido → `v0.3`
- [ ] (B) Nivel fijo de ~5 min con los enemigos y obstáculos colocados, y biomas que bajan en profundidad
- [ ] (B) Boss al final: serpiente marina segmentada, animada por código, con patrones de ataque
- [ ] (A) Dos checkpoints y reaparición en el último
- [ ] (A) Teclas 0–3: inicio, checkpoint 1, checkpoint 2 y boss
- [ ] (A) Barra de vida del boss. Derrotarlo lleva a la victoria y a los créditos
- [ ] (A) Transiciones con fade al morir, reaparecer y cambiar de escena (nada de reinicios de golpe)
- [ ] (A+B) Música CC0 para el menú, el nivel y el boss, y un SFX para **toda** interacción
- [ ] (A+B) Memoria §3: una captura y una descripción por entidad, y decisiones tomadas o descartadas
- [ ] (A+B) Memoria §4: borrador de la metodología con las capturas acumuladas

**Comprobación:** partida completa de ~5 min con boss, en la que las teclas 0–3 llevan a cada punto.

### S4 · 14–18 dic · Pulido y entrega → `v1.0`
- [ ] **Lun–Mar** (A) *Game feel*: screen shake, hit-stop, flash de daño, animación al recoger ítems
- [ ] **Lun–Mar** (B) Coherencia visual: materiales, paleta y post-procesado URP en todas las pantallas
- [ ] **Lun–Mar** (A+B) Ronda de bugs: cada uno juega partidas enteras del otro y apunta los fallos como issues
- [ ] **Mié 16** (A+B) 🔒 Congelar funcionalidades. Build de Windows en `Binari/` y probarla en otro ordenador
- [ ] **Mié 16** (B) Grabar `demo.avi` de 1 min con OBS, enseñando todas las funcionalidades, y comprimirlo con HandBrake (< 150 MB)
- [ ] **Jue 17** (A+B) Memoria final: §4 con el Gantt real, §5 conclusiones y §6 bibliografía
- [ ] **Jue 17** (A+B) Revisar el formato: índice, números de página, figuras numeradas con leyenda y citadas en el texto, texto justificado, interlineado ≤ 1,5 y sin páginas en blanco
- [ ] **Vie 18** (A) `Projecte/` sin `Library/` ni assets sin usar, `info.txt`, `NomCognoms.zip` y **entregar**

## Diagrama de Gantt (previsto)

```mermaid
gantt
    title Exercici 3D – planificación prevista
    dateFormat YYYY-MM-DD
    axisFormat %d/%m

    section Sprints
    S0 Preparación          :s0, 2026-11-17, 6d
    S1 Nave y combate       :s1, after s0, 7d
    S2 Reglas del juego     :s2, after s1, 7d
    S3 Nivel, boss y sonido :s3, after s2, 7d
    S4 Pulido y entrega     :s4, after s3, 5d

    section Jugador (A)
    Raíl y movimiento       :a1, 2026-11-17, 6d
    Apuntado, láser, bombas, roll :a2, after a1, 7d
    Escudo, HUD, ítems, escenas   :a3, after a2, 7d
    Checkpoints, teclas 0-3, fades :a4, after a3, 7d
    Game feel               :a5, after a4, 2d

    section Mundo (B)
    Arte y ficha SF64       :b1, 2026-11-17, 6d
    Ambiente, decorado, enemigo 1 :b2, after b1, 7d
    Enemigos 2-3, drops, obstáculos :b3, after b2, 7d
    Nivel y boss            :b4, after b3, 7d
    Coherencia visual       :b5, after b4, 2d

    section Compartido
    Sonido y música         :c1, 2026-12-07, 7d
    Bugs                    :c2, 2026-12-14, 2d
    Build y vídeo           :c3, 2026-12-16, 1d

    section Memoria (A+B)
    Portada, índice y §2 ficha SF64     :m1, 2026-11-17, 6d
    §3 Diagrama de pantallas y flowchart :m2, after m1, 7d
    §3 Descripción e instrucciones      :m3, after m2, 7d
    §3 Entidades y §4 borrador          :m4, after m3, 7d
    §4–§6 final y revisión de formato   :m5, 2026-12-17, 1d

    section Hitos
    v0.1 Prototipo          :milestone, 2026-11-29, 0d
    v0.2 Jugable            :milestone, 2026-12-06, 0d
    v0.3 Completo           :milestone, 2026-12-13, 0d
    Congelación             :milestone, 2026-12-16, 0d
    v1.0 Entrega            :milestone, 2026-12-18, 0d
```

Al final del proyecto se añadirá un segundo Gantt **real**, construido con las fechas de cierre de los milestones, para compararlo con este.

## Cambios de plan

| Fecha | Cambio | Motivo |
|---|---|---|
| 08/12/2026 | El S0 empieza el martes 17/11 y no el lunes 16/11. En el Gantt, la memoria se divide en un tramo por sprint | Corrección: el primer día de trabajo real fue el 17/11 |
| 22/11/2026 | Se pasa de 8 sprints (S0–S7, con entrega supuesta a mediados de enero) a 5 sprints (S0–S4). El boss pasa a S3 y el sonido se adelanta a S3 | Confirmada la entrega el viernes 18/12/2026 |
