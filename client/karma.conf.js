// Karma = the TEST RUNNER. It starts a browser (headless Chrome), loads all the
// files below into it, and runs the Jasmine tests inside that real browser.
const appRoot = '../src/StudentMgmt.Api/wwwroot/app/';

// If CHROME_BIN is not set, point Karma at the standard Chrome install path (no admin needed).
const fs = require('fs');
const defaultChrome = 'C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe';
if (!process.env.CHROME_BIN && fs.existsSync(defaultChrome)) {
  process.env.CHROME_BIN = defaultChrome;
}

module.exports = function (config) {
  config.set({
    frameworks: ['jasmine'],          // Jasmine = the test framework (describe / it / expect)

    // Load order matters: libraries -> our app -> templates -> tests.
    files: [
      'node_modules/angular/angular.js',
      'node_modules/angular-route/angular-route.js',
      'node_modules/angular-mocks/angular-mocks.js',  // gives module(), inject(), $httpBackend
      appRoot + 'app.module.js',                       // creates the module first
      appRoot + '**/*.js',                             // services + controllers (duplicates are skipped)
      appRoot + 'views/*.html',                        // HTML views (turned into JS below)
      'test/helpers/*.js',
      'test/*.spec.js'
    ],

    // ng-html2js converts each view .html into a JS file that puts the HTML into
    // $templateCache, so tests can compile the REAL view and check which buttons appear.
    preprocessors: {
      [appRoot + 'views/*.html']: ['ng-html2js']
    },
    ngHtml2JsPreprocessor: {
      // ".../wwwroot/app/views/students.html" -> "app/views/students.html" (same as templateUrl in app.module.js)
      cacheIdFromPath: function (filepath) {
        return filepath.replace(/\\/g, '/').replace(/^.*wwwroot\//, '');
      },
      moduleName: 'templates'
    },

    browsers: ['ChromeHeadless'],     // Chrome without a window
    reporters: ['progress'],
    singleRun: true                   // run once and exit (use "npm run test:watch" to keep watching)
  });
};
