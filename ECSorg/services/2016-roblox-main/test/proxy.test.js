import { expect } from "chai";
jest.mock('next/config', () => () => ({
  publicRuntimeConfig: {
    backend: {
      baseUrl: 'https://kwi.us.ci',
    }
  }
}));
jest.mock('../lib/request', () => ({
  getBaseUrl: () => 'https://kwi.us.ci',
}));

import { UrlUtilities } from "../pages/api/proxy";

describe('UrlUtilities.IsSafe()', () => {
  it('must return that a valid URL is safe', () => {
    const result = UrlUtilities.isSafe('https://kwi.us.ci/test/goodUrl');
    expect(result).eq(true);
  });

  it('must return that a valid uppercase URL is safe', () => {
    const result = UrlUtilities.isSafe(('https://kwi.us.ci/test/goodUrl').toUpperCase());
    expect(result).eq(true);
  });
  it('must return that a valid URL on different subdomain is safe', () => {
    const result = UrlUtilities.isSafe('https://api.kwi.us.ci/test/goodUrl');
    expect(result).eq(true);
  });
  it('must return that a similar but invalid url is NOT safe', () => {
    for (const item of ['https://kwius.ci/test/badUrl', 'https://kwi.us.co/test/badUrl', 'https://kwi-us.ci/test/badUrl']) {
      const result = UrlUtilities.isSafe(item);
      expect(result).eq(false);
    }
  });
});