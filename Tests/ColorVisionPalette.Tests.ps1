$ErrorActionPreference='Stop'
Add-Type -Path "$PSScriptRoot/../Assets/Scripts/ColorVisionPalette.cs"
function Check([bool]$ok,[string]$message){if(!$ok){throw $message}}
foreach($invalid in @(-1,4,999)) { Check ([ColorVisionPalette]::NormalizeMode($invalid) -eq 0) 'Invalid saved mode must fall back to original colors.' }
$names=@('red','blue','green','yellow','purple','pink','clear')
for($mode=0;$mode -le 3;$mode++){
 foreach($name in $names){
  $rgb=[ColorVisionPalette]::Get($mode,$name,0x123456)
  if($mode -eq 0){Check ($rgb -eq 0x123456) 'Original mode must preserve the exact caller color.'}
  else{Check ($rgb -ne 0x123456) 'Known color needs a mapped value.'}
  $text=[ColorVisionPalette]::BestTextRgb($rgb)
  Check ([ColorVisionPalette]::ContrastRatio($rgb,$text) -ge 4.5) 'Preview text contrast must reach 4.5:1.'
 }
 if($mode -gt 0){
  Check ([ColorVisionPalette]::Get($mode,'clear',0) -eq [ColorVisionPalette]::Get($mode,[ColorVisionPalette]::Names[6],0xFFFFFF)) 'Colorless observations cannot depend on hidden acidity or original RGB.'
  Check ([ColorVisionPalette]::Get($mode,'blue',0) -eq [ColorVisionPalette]::Get($mode,[ColorVisionPalette]::Names[1],0xFFFFFF)) 'Preview and game names must share the same mapping.'
 }
 Check ([ColorVisionPalette]::Get($mode,'unobserved',0x123456) -eq 0x123456) 'Unobserved or unknown colors must be unchanged.'
 if($mode -gt 0){foreach($name in @('red','blue','green','yellow')){
  Check ([ColorVisionPalette]::ContrastRatio([ColorVisionPalette]::Get($mode,$name,0),0) -ge 3) 'Large Stroop ink must reach 3:1 on a FIXED black card, without an answer-dependent background.'
 }}
}
Write-Output 'PASS palette mapping, original-color preservation, invalid modes, text contrast, unknown observations.'

# Numerical QA only: full-severity Machado simulation followed by CIE76 distance in D65 Lab.
# Matrices: https://raw.githubusercontent.com/colour-science/colour/develop/colour/blindness/datasets/machado2010.py
# No simulation is applied to the player view. A distance threshold is a regression guard, not a clinical claim.
Add-Type -TypeDefinition @'
using System;
public static class ColorPaletteSimulation {
 static readonly double[,] Matrix={
 {.152286,1.052583,-.204868,.114503,.786281,.099216,-.003882,-.048116,1.051998},
 {.367322,.860646,-.227968,.280085,.672501,.047413,-.011820,.042940,.968881},
 {1.255528,-.076749,-.178779,-.078411,.930809,.147602,.004733,.691367,.303900}};
 static double Lin(int v){double c=v/255.0;return c<=.04045?c/12.92:Math.Pow((c+.055)/1.055,2.4);}
 static double F(double t){return t>216.0/24389?Math.Pow(t,1.0/3):841.0/108*t+4.0/29;}
 static double[] Lab(int mode,int rgb){
  double[] v={Lin((rgb>>16)&255),Lin((rgb>>8)&255),Lin(rgb&255)};double[] c=new double[3];
  for(int i=0;i<3;i++){for(int j=0;j<3;j++)c[i]+=Matrix[mode-1,i*3+j]*v[j];c[i]=Math.Max(0,Math.Min(1,c[i]));}
  double x=F((.4124564*c[0]+.3575761*c[1]+.1804375*c[2])/.95047);
  double y=F(.2126729*c[0]+.7151522*c[1]+.0721750*c[2]);
  double z=F((.0193339*c[0]+.1191920*c[1]+.9503041*c[2])/1.08883);
  return new double[]{116*y-16,500*(x-y),200*(y-z)};
 }
 public static double Distance(int mode,int a,int b){var x=Lab(mode,a);var y=Lab(mode,b);double sum=0;for(int i=0;i<3;i++)sum+=(x[i]-y[i])*(x[i]-y[i]);return Math.Sqrt(sum);}
}
'@
# Required comparisons: four Stroop answers; litmus red/purple/blue; BTB yellow/green/blue; clear/pink.
$pairs=@(@('red','blue'),@('red','green'),@('red','yellow'),@('blue','green'),@('blue','yellow'),@('green','yellow'),@('red','purple'),@('purple','blue'),@('clear','pink'))
for($mode=1;$mode -le 3;$mode++){
 $minimum=1000.0
 foreach($pair in $pairs){
  $distance=[ColorPaletteSimulation]::Distance($mode,[ColorVisionPalette]::Get($mode,$pair[0],0),[ColorVisionPalette]::Get($mode,$pair[1],0))
  Check ($distance -ge 20) "Collapsed palette pair in simulation: mode=$mode $($pair -join '/') deltaE=$distance"
  $minimum=[Math]::Min($minimum,$distance)
 }
 Write-Output ('PASS simulation mode {0}: minimum required-pair CIE76 distance {1:F1}.' -f $mode,$minimum)
}
