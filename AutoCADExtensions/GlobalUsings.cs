// « Application » vit à deux endroits dans l'API AutoCAD :
//   • Autodesk.AutoCAD.ApplicationServices.Application       (acmgd — l'IHM complète)
//   • Autodesk.AutoCAD.ApplicationServices.Core.Application  (accoremgd — le noyau)
//
// Ce module n'utilise QUE `Application.DocumentManager`, que les deux exposent. On
// prend donc celle du noyau : elle suffit, elle évite de dépendre d'acmgd, et elle
// fonctionne aussi bien dans AutoCAD que dans le Core Console.
//
// Un alias global plutôt que 18 corrections de `using` : le nom reste `Application`
// dans tout le code, et sa résolution est la même sur les trois cibles .NET.
global using Application = Autodesk.AutoCAD.ApplicationServices.Core.Application;
