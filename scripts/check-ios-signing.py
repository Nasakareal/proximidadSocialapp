"""Select a valid App Store profile and the matching installed identity."""

import datetime
import hashlib
import os
from pathlib import Path
import plistlib
import re
import subprocess
import sys


def select_signing(bundle_id):
    identities = subprocess.check_output(
        ["security", "find-identity", "-v", "-p", "codesigning"], text=True
    )
    fingerprints = set(re.findall(r'\b([A-F0-9]{40})\s+"Apple Distribution:', identities))
    if not fingerprints:
        sys.exit("No hay una identidad Apple Distribution válida con su clave privada en Codemagic.")

    now = datetime.datetime.now(datetime.timezone.utc)
    candidates = []
    library = Path.home() / "Library"
    for directory in (
        library / "MobileDevice/Provisioning Profiles",
        library / "Developer/Xcode/UserData/Provisioning Profiles",
    ):
        for path in directory.glob("*.mobileprovision"):
            try:
                raw = subprocess.check_output(["security", "cms", "-D", "-i", str(path)])
                profile = plistlib.loads(raw)
            except (subprocess.CalledProcessError, plistlib.InvalidFileException):
                continue

            entitlements = profile["Entitlements"]
            team = entitlements.get("com.apple.developer.team-identifier")
            is_app_store = (
                not profile.get("ProvisionedDevices")
                and not profile.get("ProvisionsAllDevices")
                and not entitlements.get("get-task-allow")
                and entitlements.get("beta-reports-active") is True
                and "iOS" in profile.get("Platform", [])
            )
            if not is_app_store or entitlements.get("application-identifier") != f"{team}.{bundle_id}":
                continue

            expiry = profile["ExpirationDate"].replace(tzinfo=datetime.timezone.utc)
            if expiry <= now:
                print(f"Perfil vencido para {bundle_id}: {expiry.date()}")
                continue
            for certificate in profile["DeveloperCertificates"]:
                fingerprint = hashlib.sha1(certificate).hexdigest().upper()
                if fingerprint not in fingerprints:
                    continue
                dates = subprocess.check_output(
                    ["openssl", "x509", "-inform", "DER", "-noout", "-enddate"],
                    input=certificate,
                ).decode()
                certificate_expiry = datetime.datetime.strptime(
                    dates.strip().split("=", 1)[1], "%b %d %H:%M:%S %Y GMT"
                ).replace(tzinfo=datetime.timezone.utc)
                candidates.append((min(expiry, certificate_expiry), expiry,
                                   certificate_expiry, profile["UUID"], fingerprint))

    if not candidates:
        sys.exit(f"No hay un perfil App Store vigente para {bundle_id} con su certificado instalado.")
    _, profile_expiry, cert_expiry, uuid, fingerprint = max(candidates)
    print(f"Vencimientos UTC del perfil y certificado: {profile_expiry.date()}, {cert_expiry.date()}")
    with open(os.environ["CM_ENV"], "a", encoding="utf-8") as environment:
        environment.write(f"IOS_PROFILE_UUID={uuid}\nIOS_CERT_SHA1={fingerprint}\n")


if __name__ == "__main__":
    select_signing(sys.argv[1])
