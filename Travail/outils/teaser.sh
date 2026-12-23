# filme les plans du teaser : teaser.sh "04_tourne 05_saute" (tous si rien) ; résultat dans Logs/teaser.txt
. /b/PetiteVapeur/Travail/env.sh
cd /b/PetiteVapeur; echo "${1:-$(grep -o '\["[0-9][0-9]_[a-z]*"\]' Assets/PetiteVapeur/Tests/Teaser.cs | tr -d '[]"' | tr '\n' ' ')}" > Travail/teaser/liste.txt; rm -f Logs/teaser.txt
"/c/Program Files/Unity/Hub/Editor/6000.3.30f1/Editor/Unity.exe" -batchmode -projectPath 'B:\PetiteVapeur' -runTests -testPlatform PlayMode -testFilter PetiteVapeur.Tests.Teaser.Tourner -testResults 'B:\PetiteVapeur\Logs\teaser.xml' -logFile Logs/teaser.log -job-worker-count 1; R=$?
{ echo "sortie $R"; grep -aE "error CS|Exception:|^Plan |^Saut du|pas soufflé|Expected|But was" Logs/teaser.log | sort | uniq -c | cut -c1-300; grep -a -A4 "Exception:" Logs/teaser.log | head -12 | cut -c1-250; } > Logs/teaser.txt; cat Logs/teaser.txt
