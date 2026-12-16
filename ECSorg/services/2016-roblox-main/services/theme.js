const themeType = {
  red: 'red',
  blue: 'blue',
}
const defaultTheme = themeType.blue

const isLocalStorageAvailable = (() => {
  // @ts-ignore
  if (!process.browser) return false;
  if (typeof window === 'undefined' || !window.localStorage || !window.localStorage.getItem || !window.localStorage.setItem) return false;

  return true;
})()

const getTheme = () => {
  if (!isLocalStorageAvailable) return defaultTheme;

  const value = localStorage.getItem('rbx_theme_v1');
  if (typeof value !== 'string' || !Object.values(themeType).includes(value)) {
    localStorage.setItem('rbx_theme_v1', defaultTheme);
    return defaultTheme;
  }
  return value;
}

const setTheme = (themeString) => {
  if (!isLocalStorageAvailable || !Object.values(themeType).includes(themeString)) return;
  localStorage.setItem('rbx_theme_v1', themeString)
}

export {
  getTheme,
  setTheme,

  themeType,
}