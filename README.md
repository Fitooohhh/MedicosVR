# Proyecto Médicos VR

Simulación de cirugía y atención médica en realidad virtual para Meta Quest.

## Requisitos

- Unity 2022.3.62f2
- Android Build Support, SDK/NDK y OpenJDK instalados desde Unity Hub
- Meta XR All-In-One SDK
- Meta XR Simulator para pruebas en PC
- Meta Quest Developer Hub para instalar el APK en el visor

## Cómo abrir el proyecto

1. Clonar este repositorio.
2. En Unity Hub, seleccionar **Add project from disk**.
3. Elegir la carpeta raíz del repositorio.
4. Abrirlo con Unity 2022.3.62f2 y esperar a que Unity regenere `Library`.

## Escenas principales

- `Assets/NivelVR/Escenas/Nivel_1_Quirofano.unity`
- `Assets/NivelVR/Escenas/Nivel_2_Urgencias.unity`
- `Assets/NivelVR/Escenas/Nivel_3_Preparacion.unity` — control de contaminación del quirófano (10 fases)

## Controles del Nivel 2

- Meta Quest o Meta XR Simulator: camina con el joystick izquierdo y gira con el derecho. Apunta al equipo de la fase y tómalo con el lateral o el gatillo derecho. Lleva el tanque por el pasillo hasta la esfera amarilla y mantén el gatillo para conectarlo. El tanque se desplaza al costado a ras del piso.
- PC: usa `WASD` para caminar, las flechas izquierda y derecha para girar y `U` para tomar o devolver equipo. Lleva el equipo a la esfera amarilla y mantén `Espacio` o clic izquierdo para usarlo.
- Mantén el agarre o el clic izquierdo sobre la perilla para girarla. En PC, arrastra el mouse hacia la derecha. Lleva los dos electrodos de la bandeja a sus marcas y suelta cada uno cuando su marca cambie a verde.
- Agarra el asa y súbela para asegurar el barandal. Después pulsa **Continuar** para abrir el Nivel 3.
- Selecciona **Práctica** o **Reto** en el cartel antes de revisar el monitor. En PC también puedes usar `P`. El reto dura 2:15. Si se agota el tiempo, el botón rojo permite reintentar la fase actual.
- En el cartel inicial puedes elegir giro rápido, suave o en pasos de 30°. En PC puedes cambiarlo con `G`.
- El desfibrilador permanece en su mesa. Lleva sus dos paletas a las zonas que indica el juego y confírmalas por separado. La marca cambia a verde cuando la pieza está lo bastante cerca.
- Para probar el recorrido en una VM, usa **Medicos VR → Niveles 2 y 3 → Compilar Windows para VM**. Copia la carpeta `Builds/PruebasNivel2y3/Windows` completa.
- Para Quest, usa **Medicos VR → Niveles 2 y 3 → Compilar APK para Quest**. El APK queda en `Builds/PruebasNivel2y3`.

## Controles del Nivel 3

- Meta Quest: usa el gatillo derecho para interactuar. Mantén el agarre lateral para llevar un objeto y suéltalo sobre su destino. Puedes caminar con el joystick izquierdo incluso con un objeto en la mano. También puedes apuntar al piso y mantener el gatillo para caminar hacia allí.
- PC/Editor: usa `WASD` para caminar y clic izquierdo o `Espacio` para interactuar. También puedes mantener el clic derecho para agarrar y soltar objetos.
- Para limpiar, apunta a cada zona de la bandeja y mantén el gatillo. En PC también puedes mantener el clic izquierdo o la barra espaciadora. Cada zona cambia a verde al quedar limpia.
- En las fases de traslado también puedes pulsar una vez el gatillo o el clic izquierdo para tomar el objeto y otra vez para soltarlo.
- Los instrumentos usados van directo al contenedor naranja. El carrito guarda el instrumental limpio. El destino se resalta en verde cuando puedes soltar.
- Antes de revisar el panel, puedes activar el **Reto** para cambiar la ubicación de los instrumentos contaminados.
- Al confirmar el campo seguro, pulsa **Continuar** para pasar al Nivel 4.
- `R` reinicia el nivel.

En Play, el menú **Medicos VR → Probar Nivel 3 completo** reproduce el recorrido con rayos de prueba y registra en la consola si llega al Nivel 4.

Para generar una versión independiente de prueba, usa **Medicos VR → Nivel 3 → Compilar Windows para VM** o **Compilar APK para Quest**. Las dos compilaciones empiezan en el Nivel 3 e incluyen el Nivel 4 para verificar **Continuar**. Los archivos se guardan en `Builds/PruebasNivel3`. Copia la carpeta `Windows` completa a la VM.

El APK y las carpetas generadas por Unity no se guardan en Git.
