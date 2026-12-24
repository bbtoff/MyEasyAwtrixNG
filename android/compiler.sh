#!/bin/bash
# Fabrique MyEasyAwtrixNG.apk. Outils : JDK 17, Android platform 36 et build-tools 36, dans ../outils-android (ou $OUTILS)
# La cle de signature reste hors du depot : sans la meme cle, une mise a jour ne s'installe pas par-dessus.
set -e; cd "$(dirname "$0")"; O="${OUTILS:-../outils-android}"; J=$(ls -d "$O"/jdk/*/bin); B=$(ls -d "$O"/bt/*); P=$(ls "$O"/plat/*/android.jar); CLE="${CLE:-../cle-android}"
rm -rf sortie; mkdir -p sortie/classes sortie/dex
"$B/aapt2" compile --dir res -o sortie/res.zip
"$B/aapt2" link -o sortie/base.apk -I "$P" --manifest AndroidManifest.xml -A assets sortie/res.zip
"$J/javac" -nowarn -source 8 -target 8 -encoding UTF-8 -bootclasspath "$P" -d sortie/classes src/fr/myeasyawtrixng/app/*.java 2>&1 | grep -v "warning\|^Note" || true
"$J/java" -cp "$B/lib/d8.jar" com.android.tools.r8.D8 --release --min-api 24 --lib "$P" --output sortie/dex sortie/classes/fr/myeasyawtrixng/app/*.class
"$J/jar" uf sortie/base.apk -C sortie/dex classes.dex
"$B/zipalign" -f 4 sortie/base.apk sortie/aligne.apk
if [ ! -f "$CLE/cle.jks" ]; then mkdir -p "$CLE"; "$J/java" -version 2>/dev/null; head -c 24 /dev/urandom | base64 | tr -d '/+=\n' > "$CLE/mot-de-passe.txt"; "$J/keytool" -genkeypair -keystore "$CLE/cle.jks" -storetype PKCS12 -storepass:file "$CLE/mot-de-passe.txt" -alias appli -keyalg RSA -keysize 3072 -validity 12000 -dname "CN=MyEasyAwtrixNG" 2>/dev/null; fi
"$J/java" -jar "$B/lib/apksigner.jar" sign --ks "$CLE/cle.jks" --ks-pass "file:$CLE/mot-de-passe.txt" --out MyEasyAwtrixNG.apk sortie/aligne.apk; rm -f MyEasyAwtrixNG.apk.idsig
"$J/java" -jar "$B/lib/apksigner.jar" verify --verbose MyEasyAwtrixNG.apk | head -4; ls -l MyEasyAwtrixNG.apk
