# Construit la version navigateur dans une copie du projet, puis la range dans Builds/Web
. /b/PetiteVapeur/Travail/env.sh; cd /b/PetiteVapeur; C=Travail/web-projet; mkdir -p $C
for d in Assets Packages ProjectSettings; do MSYS_NO_PATHCONV=1 robocopy "B:\\PetiteVapeur\\$d" "B:\\PetiteVapeur\\Travail\\web-projet\\$d" /MIR /NFL /NDL /NJH /NJS /NP >/dev/null; done
rm -rf Travail/tmp/web; S=$(date +%s)
PV_BUILD="B:/PetiteVapeur/Travail/tmp/web" /b/PetiteVapeur/Travail/unity-web/Editor/Unity.exe -batchmode -quit -projectPath 'B:\PetiteVapeur\Travail\web-projet' -buildTarget WebGL -executeMethod PetiteVapeur.ProjectSetup.BuildWeb -logFile Logs/web.log -job-worker-count 4; echo "construction $? en $(( $(date +%s)-S )) s"
grep -a "Build Finished\|error CS\|Construction :" Logs/web.log | sort -u | head
[ -f Travail/tmp/web/index.html ] && cp Travail/outils/htaccess-web Travail/tmp/web/.htaccess && ls -la Travail/tmp/web Travail/tmp/web/Build && du -sh Travail/tmp/web
