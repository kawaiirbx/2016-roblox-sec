import { createUseStyles } from "react-jss";

const useButtonStyles = createUseStyles({
  buyButton: {
    width: '100%',
    paddingTop: '5px',
    paddingBottom: '5px',
    background: 'var(--roktane-accent)',
    '&:hover': {
      background: 'var(--roktane-accent-dark)',
    },
  },
  normal: {
    width: 'auto!important',
  },
  cancelButton: {
    width: '100%',
    paddingTop: '5px',
    paddingBottom: '5px',
    background: 'linear-gradient(0deg, rgba(69,69,69,1) 0%, rgba(140,140,140,1) 100%)', // top #8c8c8c bottom #454545
    border: '1px solid #404041',
    '&:hover': {
      'background': 'grey!important',
    },
  },
  continueButton: {
    width: '100%',
    paddingTop: '5px',
    paddingBottom: '5px',
    background: 'linear-gradient(0deg, rgba(8,79,192,1) 0%, rgba(5,103,234,1) 100%)', // #0567ea #084fc0
    border: '1px solid #084ea6',
    '&:hover': {
      background: 'linear-gradient(0deg, rgba(2,73,198,1) 0%, rgba(7,147,253,1) 100%); ',
    },
  },
  themeButton: {
    background: 'var(--roktane-accent-light)',
    border: '1px solid var(--roktane-accent)',
    color: 'var(--roktane-text)!important',
    '&:hover, &:focus-visible': {
      background: 'var(--roktane-accent)',
      borderColor: 'var(--roktane-accent)',
      color: 'var(--roktane-accent-contrast)!important',
    },
    '&:focus-visible': {
      outline: '2px solid var(--roktane-accent)',
      outlineOffset: '1px',
      boxShadow: '0 0 0 3px var(--roktane-focus-shadow)',
    },
    '&:active': {
      background: 'var(--roktane-accent)',
      borderColor: 'var(--roktane-accent)',
    },
  },
  badPurchaseRow: {
    marginTop: '70px',
  },
});

export default useButtonStyles