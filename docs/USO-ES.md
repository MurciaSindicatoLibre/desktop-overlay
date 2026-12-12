# Panel transparente para Macro Deck

Desktop Overlay añade **Panel transparente** al selector habitual de widgets. Una pulsación abre un panel de escritorio con tus widgets actuales; otra pulsación lo cierra.

Es una versión preliminar para Windows 11 x64 y Macro Deck 3, probada con 3.0.5 y 3.1.0, y el cliente web local `http://127.0.0.1:8193/`. Todavía no se ha enviado a revisión ni está disponible en la Store. No sustituye ni modifica la instalación original.

## Controles

- Pasa el ratón por los widgets para mostrar los controles de mover, distribuciones, configuración, cerrar y tamaño.
- Con el dedo, toca un widget para mostrar los controles temporalmente y después arrastra el control correspondiente.
- **Mover panel** desplaza todo el bloque. La flecha de tamaño cambia su escala.
- Los huecos permiten pulsar y mover las ventanas que estén debajo. Durante el arrastre del panel y los diálogos del cliente se suspende temporalmente el paso de entrada.
- La distribución de los widgets individuales se cambia desde el editor de Macro Deck.

El panel se abre en el equipo Windows donde funciona el plugin. Necesita WebView2 Runtime y usa la autenticación normal del cliente web. No compartas contraseñas o códigos al solicitar ayuda.

## Distribuciones y bloqueo

1. Coloca el bloque y ajusta su tamaño.
2. Abre **▦ Distribuciones y colocación**.
3. Escribe un nombre, por ejemplo «Trabajo», y pulsa **Guardar colocación actual**.
4. Guarda otra colocación con otro nombre. **Usar** recupera su posición y tamaño.
5. **Actualizar** sustituye la colocación guardada por la actual; **Eliminar** quita esa distribución. Ambos requieren una segunda pulsación de confirmación.
6. Activa **Bloquear colocación** para impedir arrastres y cambios de tamaño accidentales. El temporizador y los demás widgets siguen siendo utilizables. Para volver a mover el bloque, abre ▦ y desmarca la casilla. Cargar una distribución mediante **Usar** sigue estando permitido como acción deliberada.

Puedes guardar hasta 20 distribuciones con nombres de hasta 40 caracteres. Se conservan al cerrar el panel, dentro de su perfil privado. Cada distribución guarda la colocación del conjunto y su escala; el contenido y el orden de los widgets siguen siendo los del deck actual. Las distribuciones no se sincronizan entre equipos o perfiles. Mientras este menú está abierto, el overlay captura la entrada; al cerrarlo vuelven los huecos habituales.

## Límites

La selección automática prefiere una pantalla vertical 1080 × 1920. Todavía no hay selector de monitor, varios paneles, otro puerto, inicio automático ni sustitución de accesos directos. La compatibilidad con versiones posteriores de Macro Deck necesita nuevas pruebas.

Se han probado System Media, indicadores de CPU/RAM y cuenta atrás. Mostrar YouTube Music mediante System Media no equivale a haber validado un plugin independiente de YouTube Music.

## Quitar el plugin

Cierra el panel, elimina su widget del deck y desinstala Desktop Overlay desde Macro Deck. Los otros widgets y la instalación original permanecen. Conserva o elimina sus datos privados usando las opciones de datos que ofrezca Macro Deck. No borres perfiles de otros clientes.
