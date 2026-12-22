const fs = require('node:fs');
const r = require('resedit');
const pkg = require('../package.json');
const folder = 'release/' + pkg.version + '/win-unpacked';
const exePath = folder + '/ShieldVPN.exe';
const exe = r.NtExecutable.from(fs.readFileSync(exePath));
const res = r.NtExecutableResource.from(exe);
const icon = r.Data.IconFile.from(fs.readFileSync('resources/bin/logo.ico'));
r.Resource.IconGroupEntry.replaceIconsForResource(res.entries, 1, 1033, icon.icons.map(i => i.data));
const v = r.Resource.VersionInfo.fromEntries(res.entries)[0];
v.setFileVersion(...pkg.version.split('.').map(Number), 0, 1033);
v.setProductVersion(...pkg.version.split('.').map(Number), 0, 1033);
v.setStringValues({lang:1033,codepage:1200},{
 CompanyName:pkg.author,FileDescription:'ShieldVPN',InternalName:'ShieldVPN',
 OriginalFilename:'ShieldVPN.exe',ProductName:'ShieldVPN',LegalCopyright:pkg.build.copyright
});
v.outputToResourceEntries(res.entries);
res.outputResource(exe);
fs.writeFileSync(exePath,Buffer.from(exe.generate()));
fs.copyFileSync('../LICENSE',folder+'/ShieldVPN-LICENSE.txt');

