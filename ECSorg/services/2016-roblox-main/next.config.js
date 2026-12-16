const fs = require('fs');
const path = require('path');
const configPath = path.join(__dirname, path.sep + 'config.json');
if (!fs.existsSync(configPath)) {
  throw new Error('Configuration could not be found at location: ' + configPath);
}
const config = JSON.parse(fs.readFileSync(configPath).toString('utf-8'));
const backendBaseUrl = config.serverRuntimeConfig.backend.baseUrl;

module.exports = {
  reactStrictMode: true,
  serverRuntimeConfig: config.serverRuntimeConfig,
  publicRuntimeConfig: config.publicRuntimeConfig,
  async rewrites() {
    if (!backendBaseUrl) {
      return [];
    }
    return [
      {
        source: '/auth/:path*',
        destination: `${backendBaseUrl}/auth/:path*`,
      },
      {
        source: '/apisite/:path*',
        destination: `${backendBaseUrl}/apisite/:path*`,
      },
      {
        source: '/images/:path*',
        destination: `${backendBaseUrl}/images/:path*`,
      },
      {
        source: '/internal/:path*',
        destination: `${backendBaseUrl}/internal/:path*`,
      },
      {
        source: '/Feeds/GetUserFeed',
        destination: `${backendBaseUrl}/Feeds/GetUserFeed`,
      },
    ];
  },
  async redirects() {
    return [
      {
        source: '/catalog.aspx',
        destination: '/catalog',
        permanent: true,
      },
      /*
      {
        source: '/catalog/:id/:name',
        destination: '/redirect-item?id=:id',
        permanent: false,
      },
       */
      {
        source: '/groups/:id/:name',
        destination: '/My/Groups.aspx?gid=:id',
        permanent: false,
      },
      {
        source: '/promotions.html',
        destination: '/promotions',
        permanent: false,
      },
      {
        source: '/promotion.shtml',
        destination: '/promotions',
        permanent: false,
      },
      {
        source: '/robux.html',
        destination: '/robux',
        permanent: false,
      },
    ]
  },
  webpack: (config, { buildId, dev, isServer, defaultLoaders, webpack }) => {
    return config
  },
}
