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

## Controles del Nivel 3

- Meta Quest: usa el gatillo derecho para revisar. Mantén el agarre lateral para mover un objeto y suéltalo sobre su destino. Muévete con el joystick izquierdo.
- PC/Editor: clic izquierdo para revisar, mantén el clic derecho para mover y usa `WASD` para caminar.
- Para limpiar, apunta a cada zona de la bandeja y mantén el gatillo. En PC también puedes mantener el clic izquierdo o la barra espaciadora. Cada zona cambia a verde al quedar limpia.
- En las fases de traslado también puedes pulsar una vez el gatillo o el clic izquierdo para tomar el objeto y otra vez para soltarlo.
- Los instrumentos usados van directo al contenedor naranja. El carrito guarda el instrumental limpio. El destino se resalta en verde cuando puedes soltar.
- Al confirmar el campo seguro, pulsa **Continuar** para pasar al Nivel 4.
- `R` reinicia el nivel.

En Play, el menú **Medicos VR → Probar Nivel 3 completo** reproduce el recorrido con rayos de prueba y registra en la consola si llega al Nivel 4.

El APK y las carpetas generadas por Unity no se guardan en Git.
