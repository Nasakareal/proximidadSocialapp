# Publicación iOS con Codemagic

El workflow `proximidad-social-ios` compila una IPA de App Store, incrementa el número de build usando TestFlight y sube el resultado a TestFlight. No envía automáticamente la versión a revisión pública.

## Configuración privada necesaria en Codemagic

1. Conectar este repositorio y seleccionar `codemagic.yaml`.
2. En **Team integrations > Developer Portal**, registrar una llave de App Store Connect con permiso **App Manager** y el nombre `codemagic-api`.
3. En **Code signing identities**, generar o cargar un certificado **Apple Distribution** y obtener un perfil **App Store** para `mx.gob.michoacan.proximidadsocial`.
4. Crear previamente la app con ese mismo Bundle ID en App Store Connect.
5. Ejecutar `Proximidad Social - iOS App Store`. La IPA queda como artefacto y se publica en TestFlight.

Si la integración ya existe con otro nombre, cambiar únicamente `integrations.app_store_connect` en `codemagic.yaml`.

## Datos de la ficha de Apple

- Nombre: Proximidad Social
- Bundle ID: `mx.gob.michoacan.proximidadsocial`
- Versión: `1.1.0`
- Plataforma mínima: iOS 15
- Cifrado no exento: no
- Permisos declarados: ubicación durante uso, cámara, lectura de fototeca y guardado de evidencias solicitado por el usuario

Apple exige completar en App Store Connect la categoría, la URL pública de privacidad, las capturas, la información de revisión y las respuestas de privacidad. Esos datos pertenecen a la cuenta y no deben guardarse como secretos en el repositorio.
