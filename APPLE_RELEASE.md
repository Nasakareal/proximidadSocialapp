# Publicación iOS con Codemagic

El workflow manual **iOS TestFlight** (`ios-testflight`) compila la IPA firmada y la sube a TestFlight. La revisión pública se inicia por separado en App Store Connect.

## Configuración privada necesaria en Codemagic

1. Conectar este repositorio y seleccionar `codemagic.yaml`.
2. En el equipo **CASV**, usar la integración existente **Codemagic Seguridad Vial** en **Team integrations > Developer Portal**.
3. En **Code signing identities**, comprobar que el perfil existente `ios_dist_proximidad_social` tenga asociado un certificado **Apple Distribution** vigente. Codemagic carga la firma registrada para el tipo `app_store` y el Bundle ID `mx.gob.michoacan.proximidadsocial`.
4. Crear previamente la app con ese mismo Bundle ID en App Store Connect. En Codemagic, crear el grupo `apple_release` con `APP_STORE_APPLE_ID`, el ID numérico de la ficha de la app.
5. Verificar que la cuenta tenga vigentes la membresía y los acuerdos requeridos, y que la integración conserve acceso a la ficha. Si se renovó el certificado, cargar su clave privada y regenerar el perfil con ese certificado.
6. En Codemagic, pulsar **Start new build**, elegir la rama y seleccionar **iOS TestFlight**. La IPA queda como artefacto y se publica en TestFlight. Para una prueba de simulador, elegir **iOS Simulator App Preview**.

Los dos workflows usan Xcode 26.6, el SDK .NET 10.0.401 y su conjunto de cargas de trabajo. El workflow de TestFlight valida la identidad Apple Distribution y el perfil App Store del Bundle ID y muestra sus vencimientos. Conserva la versión comercial de `ProximidadSocialApp.csproj` y asigna el siguiente número entero después del mayor número de build de TestFlight para iOS. Antes de publicar verifica la firma de la IPA, su Bundle ID y el manifiesto de privacidad incluido.

## Datos de la ficha de Apple

- Nombre: Proximidad Social
- Bundle ID: `mx.gob.michoacan.proximidadsocial`
- Versión: `1.1.0`
- Plataforma mínima: iOS 15
- Cifrado no exento: no
- Permisos declarados: ubicación durante uso, cámara, lectura de fototeca y guardado de evidencias solicitado por el usuario

Apple exige completar en App Store Connect la categoría, la URL pública de privacidad, las capturas, la información de revisión y las respuestas de privacidad. Esos datos pertenecen a la cuenta y no deben guardarse como secretos en el repositorio.

## Prueba en un iPhone físico

1. Iniciar sesión con internet para descargar los catálogos y luego activar el modo avión. Abrir una nueva actividad, capturar coordenadas, rellenar parte del formulario y agregar una fotografía.
2. Cerrar la app y volver a abrirla sin internet. Pulsar **Registrar actividad** y **Crear nueva** para comprobar que el formulario abre vacío. Volver sin capturar, pulsar **Registrar actividad** y **Continuar borrador**. Comprobar los campos, las coordenadas y la foto.
3. Completar el domicilio a mano y pulsar **Enviar actividad**. Comprobar que aparece en **Borradores y pendientes**. Recuperar internet y verificar que el servidor asigna un solo folio y recibe las evidencias. Repetir pasando la app a segundo plano.

iOS decide cuándo concede tiempo de ejecución en segundo plano. Tras forzar el cierre desde el selector de apps, volver a abrirla con conexión para sincronizar.
