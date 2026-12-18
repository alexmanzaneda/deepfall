# Memoria

Fuente LaTeX de `memoria.pdf`, con la estructura del enunciado: El joc · Descripció del projecte · Metodologia · Conclusions · Bibliografia.

## Compilar

Desde esta carpeta:

```
latexmk -pdf -outdir=build memoria.tex
```

El PDF queda en `build/memoria.pdf`. La carpeta `build/` está en el `.gitignore`.

## Convenciones

- `\pendent{...}`: texto que falta. Sale en rojo en el PDF. Antes de entregar, `grep -rn "\\pendent" docs/memoria` no debe encontrar nada.
- `\figura[ancho]{fichero.png}{Leyenda}{fig:etiqueta}`: figura numerada con leyenda. Si `images/fichero.png` aún no existe, sale un recuadro con el nombre del fichero que falta. El enunciado exige que toda figura se cite y se comente en el texto (`figura~\ref{fig:etiqueta}`).
- Las imágenes van en `images/` (capturas en JPG para que pesen poco). El diagrama de pantallas, el flowchart y los dos Gantt (`seccions/*.tex`) se dibujan con TikZ.
- El Gantt previsto (`seccions/gantt-previst.tex`) se dibuja con TikZ a partir de `../metodologia/planificacion.md`. Si cambia el plan, hay que cambiar los dos.
