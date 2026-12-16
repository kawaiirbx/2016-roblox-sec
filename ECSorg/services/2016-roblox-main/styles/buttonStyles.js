import { createUseStyles } from "react-jss";

const useButtonStyles = createUseStyles({
  buyButton: {
    width: '100%',
    paddingTop: '5px',
    paddingBottom: '5px',
    background: 'linear-gradient(0deg, rgba(0,113,0,1) 0%, rgba(64,193,64,1) 100%)', // 40c140 #007100
    '&:hover': {
      background: 'linear-gradient(0deg, rgba(71,232,71,1) 0%, rgba(71,232,71,1) 100%)', // 47e847 02a101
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
  pinkButton: {
    background: '#e8a9c2',
    border: '1px solid #d88daa',
    color: '#1e1e1f!important',
    '&:hover, &:focus-visible': {
      background: '#de91ae',
      borderColor: '#ca7b99',
    },
    '&:focus-visible': {
      outline: '2px solid #d88daa',
      outlineOffset: '1px',
      boxShadow: '0 0 0 3px rgba(232, 169, 194, 0.35)',
    },
    '&:active': {
      background: '#d985a4',
      borderColor: '#ca7b99',
    },
  },
  badPurchaseRow: {
    marginTop: '70px',
  },
});

export default useButtonStyles