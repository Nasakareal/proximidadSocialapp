# Publicación iOS con Codemagic

El workflow `proximidad-social-ios` compila una IPA de App Store, incrementa el número de build usando TestFlight y sube el resultado a TestFlight. No envía automáticamente la versión a revisión pública.

## Configuración privada necesaria en Codemagic

1. Conectar este repositorio y seleccionar `codemagic.yaml`.
2. En **Team integrations > Developer Portal**, registrar una llave de App Store Connect con permiso **App Manager** y el nombre `codemagic-api`.
3. En **Code signing identities**, generar o cargar un certificado **Apple Distribution** y obtener un perfil **App Store** para `mx.gob.michoacan.proximidadsocial`.
4. Crear previamente la app con ese mismo Bundle ID en App Store Connect. En Codemagic, crear el grupo `apple_release` con `APP_STORE_APPLE_ID`, el ID numérico de la ficha de la app.
5. Verificar que la cuenta tenga vigentes la membresía y los acuerdos requeridos, y que la integración conserve acceso a la ficha. Si se renovó el certificado, cargar su clave privada y regenerar el perfil con ese certificado.
6. Ejecutar `Proximidad Social - iOS App Store`. La IPA queda como artefacto y se publica en TestFlight.

Si la integración ya existe con otro nombre, cambiar únicamente `integrations.app_store_connect` en `codemagic.yaml`.

Los dos workflows usan Xcode 26.6, el SDK .NET 10.0.401 y su conjunto de cargas de trabajo. El workflow de TestFlight valida primero la identidad Apple Distribution y el perfil App Store del Bundle ID, muestra sus vencimientos y consulta el número de build en App Store Connect. Antes de publicar verifica la firma de la IPA, su Bundle ID y el manifiesto de privacidad incluido.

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
