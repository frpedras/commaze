// Rebuild the Snowy scene, prefabs and materials from the existing level templates.
// Run after GenerateSnowyTextures.js. Generated assets are intended to be edited in Unity.
const fs = require('fs');
const crypto = require('crypto');
const read = p => fs.readFileSync(p, 'utf8').replace(/\r\n/g, '\n');
const write = (p, s) => fs.writeFileSync(p, s);
const guid = name => crypto.createHash('sha256').update('cozymaze-snowy-v1/'+name).digest('hex').slice(0,32);
const oldGuid = p => read(p+'.meta').match(/guid: ([a-f0-9]{32})/)[1];
const meta = (p, importer) => write(p+'.meta', `fileFormatVersion: 2\nguid: ${guid(p)}\n${importer}`);
const folder = p => { fs.mkdirSync(p,{recursive:true}); meta(p,'folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n'); };
folder('Assets/Materials/Snowy'); folder('Assets/Prefabs/Snowy');
const map = new Map();
const textureNames = ['VillageStone','SnowDrifts','WarmTimber'];
for (const name of textureNames) {
  const p='Assets/Materials/Snowy/'+name+'.png';
  write(p+'.meta',read('Assets/Materials/Forest/ForestLitter.png.meta').replace(/guid: [a-f0-9]{32}/, 'guid: '+guid(p)));
}
const materialSpecs = [
  ['ForestWall','VillageStone','VillageStone','4','0.045'],
  ['ForestFloor','SnowDrifts','SnowDrifts','4','0.028'],
  ['ForestTotemWood','WarmTimber','WarmTimber','1.8','0.025'],
  ['ForestTotemPanel','CarvedPanel','VillageStone','2','0.035'],
  ['ForestLettering','FrostLettering'], ['ForestBronze','WinterBrass'],
  ['ForestEnamel','WinterEnamel'], ['ForestLeaves','WinterAccent'], ['ForestSky','WinterSky']
];
for (const [source,name,texture,size,relief] of materialSpecs) {
  const src='Assets/Materials/Forest/'+source+'.mat', dst='Assets/Materials/Snowy/'+name+'.mat';
  map.set(oldGuid(src),guid(dst));
  let s=read(src).replace(/^  m_Name:.*$/m,'  m_Name: '+name);
  if(texture) s=s.replace(/(m_Texture: \{fileID: 2800000, guid: )[a-f0-9]{32}/, '$1'+guid('Assets/Materials/Snowy/'+texture+'.png'))
    .replace(/_WorldSize: [\d.]+/,'_WorldSize: '+size).replace(/_Relief: [\d.]+/,'_Relief: '+relief)
    .replace(/_Tint: \{r: [^}]+\}/,'_Tint: {r: 1, g: 1, b: 1, a: 1}');
  if(name==='WinterSky') s=s.replace(/_ZenithColor: .*/,'_ZenithColor: {r: 0.19, g: 0.39, b: 0.62, a: 1}')
    .replace(/_HorizonColor: .*/,'_HorizonColor: {r: 0.94, g: 0.78, b: 0.65, a: 1}')
    .replace(/_GroundColor: .*/,'_GroundColor: {r: 0.57, g: 0.66, b: 0.74, a: 1}')
    .replace(/_CloudColor: .*/,'_CloudColor: {r: 1, g: 0.90, b: 0.79, a: 1}')
    .replace(/_CloudShade: .*/,'_CloudShade: {r: 0.56, g: 0.66, b: 0.76, a: 1}')
    .replace(/_CloudCover: [\d.]+/,'_CloudCover: 0.48')
    .replace(/_SunDirection: .*/,'_SunDirection: {r: 0.409576, g: 0.573576, b: -0.709406, a: 0}');
  if(name==='WinterEnamel') s=s.replace(/_Color: \{r: [^}]+\}/,'_Color: {r: 0.12, g: 0.29, b: 0.39, a: 1}');
  if(name==='FrostLettering') s=s.replace(/_OutlineColor: .*/,'_OutlineColor: {r: 0.04, g: 0.09, b: 0.15, a: 0.95}');
  write(dst,s);
  write(dst+'.meta',read(src+'.meta').replace(/guid: [a-f0-9]{32}/,'guid: '+guid(dst)));
}
const windowMat='Assets/Materials/Snowy/WarmWindow.mat';
let wm=read('Assets/Materials/Forest/ForestWall.mat').split('  m_SavedProperties:')[0]
  .replace(/^  m_Name:.*$/m,'  m_Name: Warm Window')
  .replace(/m_Shader: .*/,'m_Shader: {fileID: 4800000, guid: 47fd1e73beaa433497a3b6ee11ee37a2, type: 3}');
wm+=`  m_SavedProperties:\n    serializedVersion: 3\n    m_TexEnvs: []\n    m_Ints: []\n    m_Floats: []\n    m_Colors:\n    - _Glow: {r: 1, g: 0.69, b: 0.32, a: 1}\n  m_BuildTextureStacks: []\n  m_AllowLocking: 1\n`;
write(windowMat,wm); meta(windowMat,'NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 2100000\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n');
const prefabs=['Wall','Floor','Sign','MazeWinnerScreen'];
for(const name of prefabs) map.set(oldGuid('Assets/Prefabs/Forest/'+name+'.prefab'),guid('Assets/Prefabs/Snowy/'+name+'.prefab'));
function remap(s) { for(const [a,b] of map) s=s.split(a).join(b); return s; }
for(const name of prefabs) {
  const src='Assets/Prefabs/Forest/'+name+'.prefab', dst='Assets/Prefabs/Snowy/'+name+'.prefab';
  let s=remap(read(src));
  if(name==='Wall') {
    s=s.replace('guid: 7574ed4bc799468bb2ab8ca80cc7d04c','guid: 3b8fce687b844c5eb3d6c491f01d462a');
    s=s.replace(/(  m_Script: \{fileID: 11500000, guid: 3b8fce687b844c5eb3d6c491f01d462a, type: 3\}\n  m_Name:\n  m_EditorClassIdentifier:)/,
      `$1\n  snow: {fileID: 2100000, guid: ${guid('Assets/Materials/Snowy/SnowDrifts.mat')}, type: 2}\n  timber: {fileID: 2100000, guid: ${guid('Assets/Materials/Snowy/WarmTimber.mat')}, type: 2}\n  windows: {fileID: 2100000, guid: ${guid(windowMat)}, type: 2}`);
  }
  write(dst,s); write(dst+'.meta',read(src+'.meta').replace(/guid: [a-f0-9]{32}/,'guid: '+guid(dst)));
}
let scene=remap(read('Assets/Scenes/Forest.unity'));
// Snow replaces the Forest rain system.
scene=scene.replace(/--- !u!1 &1900000004\n[\s\S]*?(?=--- !u!1660057539 &9223372036854775807)/,'');
scene=scene.replace('  - {fileID: 1900000005}\n','');
scene=scene.replace('m_Name: Forest Soundscape','m_Name: Snowy Soundscape')
  .replace('6b79fcabc98a4995b762041f07a50d29',guid('Assets/Audio/SnowyVillageAmbient.wav'));
scene=scene.replace('m_FogColor: {r: 0.45, g: 0.57, b: 0.38, a: 1}','m_FogColor: {r: 0.72, g: 0.81, b: 0.89, a: 1}')
  .replace('m_AmbientSkyColor: {r: 0.30, g: 0.37, b: 0.25, a: 1}','m_AmbientSkyColor: {r: 0.48, g: 0.59, b: 0.73, a: 1}')
  .replace('m_AmbientEquatorColor: {r: 0.16, g: 0.22, b: 0.13, a: 1}','m_AmbientEquatorColor: {r: 0.35, g: 0.44, b: 0.55, a: 1}')
  .replace('m_AmbientGroundColor: {r: 0.065, g: 0.08, b: 0.035, a: 1}','m_AmbientGroundColor: {r: 0.19, g: 0.23, b: 0.30, a: 1}')
  .replace('m_Color: {r: 1, g: 0.95686275, b: 0.8392157, a: 1}','m_Color: {r: 1, g: 0.84, b: 0.68, a: 1}');
// Match the directional light to the low winter sun in the skybox.
scene=scene.replace(/(--- !u!4 &705507995[\s\S]*?m_LocalRotation: )\{[^}]+\}/,
  '$1{x: 0.2904595, y: -0.24684011, z: 0.07782839, w: 0.92121983}')
  .replace('m_LocalEulerAnglesHint: {x: 100, y: -30, z: 0}','m_LocalEulerAnglesHint: {x: 35, y: -30, z: 0}');
scene=scene.replace('--- !u!1660057539 &9223372036854775807',`--- !u!1 &1900000004\nGameObject:\n  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n  m_PrefabAsset: {fileID: 0}\n  serializedVersion: 6\n  m_Component:\n  - component: {fileID: 1900000005}\n  - component: {fileID: 1900000006}\n  m_Layer: 0\n  m_Name: Snowfall\n  m_TagString: Untagged\n  m_Icon: {fileID: 0}\n  m_NavMeshLayer: 0\n  m_StaticEditorFlags: 0\n  m_IsActive: 1\n--- !u!4 &1900000005\nTransform:\n  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n  m_PrefabAsset: {fileID: 0}\n  m_GameObject: {fileID: 1900000004}\n  serializedVersion: 2\n  m_LocalRotation: {x: 0, y: 0, z: 0, w: 1}\n  m_LocalPosition: {x: 0, y: 0, z: 0}\n  m_LocalScale: {x: 1, y: 1, z: 1}\n  m_ConstrainProportionsScale: 0\n  m_Children: []\n  m_Father: {fileID: 0}\n  m_LocalEulerAnglesHint: {x: 0, y: 0, z: 0}\n--- !u!114 &1900000006\nMonoBehaviour:\n  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n  m_PrefabAsset: {fileID: 0}\n  m_GameObject: {fileID: 1900000004}\n  m_Enabled: 1\n  m_EditorHideFlags: 0\n  m_Script: {fileID: 11500000, guid: 6afc56e7b5cf4661a519eaf0590bfb7a, type: 3}\n  m_Name:\n  m_EditorClassIdentifier:\n  snowShader: {fileID: 4800000, guid: f2c8a47bd1dd4d41aa9bc21d8e780bc0, type: 3}\n  flakesPerSecond: 220\n--- !u!1660057539 &9223372036854775807`);
scene=scene.replace('  - {fileID: 1900000002}\n','  - {fileID: 1900000002}\n  - {fileID: 1900000005}\n');
const scenePath='Assets/Scenes/Snowy Village.unity';
write(scenePath,scene); meta(scenePath,'DefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n');
write('Assets/Audio/SnowyVillageAmbient.wav.meta',read('Assets/Audio/EgyptSunsetAmbient.wav.meta')
  .replace(/guid: [a-f0-9]{32}/,'guid: '+guid('Assets/Audio/SnowyVillageAmbient.wav')));
console.log('Created Snowy Village assets and scene.');
