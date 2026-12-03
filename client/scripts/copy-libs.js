// Runs automatically after "npm install" (see "postinstall" in package.json).
// Copies the AngularJS files from node_modules into the API's wwwroot/lib folder,
// because IIS Express only serves files that are inside wwwroot.
const fs = require('fs');
const path = require('path');

const target = path.join(__dirname, '..', '..', 'src', 'StudentMgmt.Api', 'wwwroot', 'lib');
const files = [
  'angular/angular.min.js',
  'angular-route/angular-route.min.js'
];

fs.mkdirSync(target, { recursive: true });
for (const file of files) {
  const source = path.join(__dirname, '..', 'node_modules', file);
  fs.copyFileSync(source, path.join(target, path.basename(file)));
  console.log('Copied ' + file + ' -> wwwroot/lib');
}
