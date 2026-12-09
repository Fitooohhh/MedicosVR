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

La secuencia queda ordenada así y está incluida en Build Settings:

1. `Menu_Principal` → botón **JUGAR**
2. `Nivel_1_Quirofano` → `Nivel_2_Urgencias`
3. `Nivel_2_Urgencias` → `Nivel_3_Preparacion`
4. `Nivel_3_Preparacion` → `Nivel_4_Recuperacion`
5. `Nivel_4_Recuperacion` corregido → `Nivel_5_Estabilizacion`

Las escenas están en `Assets/NivelVR/Escenas/`. El menú y el nivel 4 corregido forman parte de la misma rama `nivel-4-recuperacion`, así que al clonar la rama se obtiene el recorrido completo.

## Controles del Nivel 3

- Meta Quest: usa el gatillo derecho para revisar. Mantén el agarre lateral para mover un objeto y suéltalo sobre su destino. Muévete con el joystick izquierdo.
- PC/Editor: clic izquierdo para revisar, mantén el clic derecho para mover y usa `WASD` para caminar.
- Para limpiar, apunta a cada zona de la bandeja y mantén el gatillo. En PC también puedes mantener el clic izquierdo o la barra espaciadora. Cada zona cambia a verde al quedar limpia.
- En las fases de traslado también puedes pulsar una vez el gatillo o el clic izquierdo para tomar el objeto y otra vez para soltarlo.
- Los instrumentos usados van directo al contenedor naranja. El carrito guarda el instrumental limpio. El destino se resalta en verde cuando puedes soltar.
- Al confirmar el campo seguro, pulsa **Continuar** para pasar al Nivel 4.
- `R` reinicia el nivel.

En Play, el menú **Medicos VR → Probar Nivel 3 completo** reproduce el recorrido con rayos de prueba y registra en la consola si llega al Nivel 4.

## Controles del Nivel 4

- El botón **Continuar** del Nivel 3 abre Recuperación. Para probar directamente, abre `Nivel_4_Recuperacion.unity` y pulsa **Play**.
- Meta Quest: apunta con el mando derecho y pulsa el gatillo para revisar o confirmar. En los traslados, mantén el agarre lateral y suelta sobre el destino marcado. También puedes pulsar el gatillo para tomar y volver a pulsarlo para colocar.
- PC/Editor: clic izquierdo para revisar o confirmar. Mantén el clic derecho para mover y suelta sobre el destino, o usa dos clics izquierdos. Usa `WASD` para caminar, las flechas izquierda/derecha para girar y `R` para reiniciar.
- Tras las diez fases, el informe muestra los objetivos completados y los intentos a corregir. **Continuar** abre el Nivel 5.
- En Play, **Medicos VR → Probar Nivel 4 completo** recorre las fases con rayos físicos y comprueba el informe.

Recuperación reutiliza la mesa quirúrgica, el paciente, el monitor y el tanque de los niveles anteriores. Los accesorios se vinculan a los modelos compartidos de `Assets/Modelos_Companero` y `Assets/Resources/Nivel3`.

El APK y las carpetas generadas por Unity no se guardan en Git.
