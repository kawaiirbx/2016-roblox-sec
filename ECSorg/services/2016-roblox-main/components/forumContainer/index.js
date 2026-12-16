import UserAdvertisement from "../userAdvertisement";
import {createUseStyles} from "react-jss";

const useStyles = createUseStyles({
  forumColumn: {
  },
  forumContainer: {
    minWidth: '900px',
    '& button:not(:disabled)': {
      background: 'var(--roktane-accent-light)',
      border: '1px solid var(--roktane-accent)',
      color: '#1e1e1f',
      '&:hover': {
        background: 'var(--roktane-accent)',
        borderColor: 'var(--roktane-accent)',
      },
    },
    '& button:focus, & button:focus-visible': {
      outline: '2px solid var(--roktane-accent-light)',
      outlineOffset: '1px',
      boxShadow: '0 0 0 3px var(--roktane-focus-shadow)',
    },
    '& button:active': {
      background: 'var(--roktane-accent-light)',
      borderColor: 'var(--roktane-accent)',
      color: '#1e1e1f',
    },
    '& a:focus-visible': {
      outline: '2px solid var(--roktane-accent-light)',
      outlineOffset: '1px',
    },
    '& a:active': {
      color: 'var(--roktane-text)',
    },
    '& input:focus, & textarea:focus': {
      outline: '2px solid var(--roktane-accent-light)',
      outlineOffset: '1px',
      borderColor: 'var(--roktane-accent)',
      boxShadow: '0 0 0 3px var(--roktane-focus-shadow)',
    },
    '& select:focus': {
      outline: '2px solid var(--roktane-accent-light)',
      outlineOffset: '1px',
      borderColor: 'var(--roktane-accent)',
      boxShadow: '0 0 0 3px var(--roktane-focus-shadow)',
    },
  },
});

const ForumContainer = props => {
  const s = useStyles();
  return <div className={'container ' + s.forumContainer}>
    <div className='row'>
      <div className='col-10'>
        <UserAdvertisement type={1} />
        <div className='mt-4'>
          <div className='bg-white pt-2 pb-2'>
            {props.children}
          </div>
        </div>
      </div>
      <div className='col-2'>
        <UserAdvertisement type={2} />
      </div>
    </div>
  </div>
}

export default ForumContainer;