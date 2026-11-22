# Metodología

Esta carpeta guarda **todas las evidencias de cómo nos hemos organizado**. La sección 4 de la memoria ("Metodologia") se escribe a partir de lo que hay aquí.

## Qué metodología seguimos

Usamos un **Scrum ligero adaptado a un equipo de dos personas**:

- **Sprints de 1 semana** (de lunes a domingo). Cada sprint termina con una versión jugable o, al menos, que compila.
- **Product backlog**: la lista de todo lo que hay que hacer en el proyecto. Sale del checklist del enunciado (ver `CLAUDE.md`).
- **Sprint backlog**: las tareas que nos comprometemos a hacer esa semana.
- **Tablero kanban** con 4 columnas, las que pide el enunciado:

  | Columna | Significado |
  |---|---|
  | **Forecast** | Previsto para este sprint, todavía sin repartir ni empezar |
  | **To do** | Repartido y listo para empezar |
  | **In progress** | Alguien está trabajando en ello ahora mismo |
  | **Done** | Cumple la *definición de hecho* (abajo) |

- **Reunión semanal** (lunes, ~30 min). En la misma reunión hacemos tres cosas:
  1. *Review*: qué se ha hecho del sprint anterior (se enseña en Play).
  2. *Retro*: qué ha ido bien, qué ha ido mal y qué cambiamos.
  3. *Planning*: qué entra en el sprint nuevo y quién lo hace.

  Se deja un acta en [`reuniones/`](reuniones/).

### Por qué esta metodología (justificación para la memoria)

- Con poco más de 4 semanas (del 16/11 al 18/12) y dos personas, un sprint semanal da un punto de control frecuente sin burocracia.
- Uno de los dos está aprendiendo Unity. Las tareas pequeñas y comprobables ("dale a Play y deberías ver X") reducen el riesgo de bloquearse.
- El enunciado pide un juego jugable sí o sí (sin reglas o sin reinicio = 0). Por eso priorizamos tener **cada semana algo que funcione de principio a fin** antes que pulir.

### Definición de hecho (Definition of Done)

Una tarea solo pasa a **Done** cuando:

- [ ] Funciona en Play sin errores en la consola.
- [ ] Está commiteada en `main` y el commit referencia la tarea (`#12`).
- [ ] Si es una entidad visible, tiene una captura en [`capturas/`](capturas/) (la usaremos en la memoria, sección 3).
- [ ] Si se ha consultado alguna fuente, está apuntada en [`../bibliografia.md`](../bibliografia.md).

## Herramientas (todo junto al repositorio)

| Lo que pide el enunciado | Dónde vive | Qué capturamos para la memoria |
|---|---|---|
| Seguimiento de tareas ("Trello o Slack") | **GitHub Issues** (una tarea = un issue) + **GitHub Projects** (tablero con las 4 columnas) | El tablero al **inicio** y al **final** de cada sprint |
| Sprints con backlog | **Milestones** de GitHub (un milestone = un sprint) + el fichero [`sprints/sprint-NN.md`](sprints/) | Página del milestone (abierto y cerrado) |
| Versiones, fitas obertes i tancades | **Tags/Releases** de git (`v0.1`, `v0.2`, …) al cerrar cada hito | Lista de releases y de milestones cerrados |
| Diagrama de Gantt | [`planificacion.md`](planificacion.md) (Mermaid; GitHub lo dibuja) | El Gantt previsto (inicio) y el real (final) |
| Reuniones semanales | [`reuniones/AAAA-MM-DD.md`](reuniones/) | Se citan o resumen en la memoria |
| El vostre git | El propio historial | `Insights → Contributors`, `Insights → Network` y un `git log --oneline --graph` |

> **Por qué GitHub Projects y no Trello**: todo queda enlazado. Cada commit que menciona `#12` aparece dentro del issue 12, y cerrar el issue mueve la tarjeta a Done. Así la evidencia es real y trazable, que es justo lo que pide el enunciado.

## Convenciones de git

- Mensajes de commit en imperativo y cortos, con el issue al final: `Añade barrel roll con invulnerabilidad (#14)`.
- `Closes #14` en el mensaje cierra el issue automáticamente al llegar a `main`.
- Al final de cada sprint se pone un tag: `git tag sprint-01`. En los hitos importantes, además, una Release (`v0.1`, …).

## Rutina semanal de capturas

Las capturas **no se pueden reconstruir después**, así que hay que hacerlas en el momento. Cada lunes, en la reunión:

1. Tablero de GitHub Projects **antes** de mover nada (= final del sprint anterior).
2. Página del milestone del sprint que se cierra.
3. Tablero **después** de la planning (= inicio del sprint nuevo).
4. Un par de capturas del juego en Play (el progreso visual de la semana).

Cómo nombrarlas: ver [`capturas/README.md`](capturas/README.md).

## Estructura de esta carpeta

```
docs/metodologia/
├── README.md            ← este fichero
├── planificacion.md     ← plan semanal, hitos y Gantt
├── sprints/             ← un fichero por sprint (forecast + resultado + retro)
├── reuniones/           ← un acta por reunión semanal
├── capturas/            ← pantallazos de tablero, milestones, git y juego
└── plantillas/          ← plantillas de sprint y de acta para copiar
```
