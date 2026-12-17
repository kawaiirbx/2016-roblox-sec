import UserAdvertisement from "../userAdvertisement";
import {createUseStyles} from "react-jss";

const useStyles = createUseStyles({
  forumColumn: {
  },
  forumContainer: {
    minWidth: '900px',
    '& button:not(:disabled)': {
      background: '#FD7C7C',
      border: '1px solid #FD7C7C',
      color: '#1e1e1f',
      '&:hover': {
        background: '#F56A6A',
        borderColor: '#E96565',
      },
    },
    '& button:focus, & button:focus-visible': {
      outline: '2px solid #FD7C7C',
      outlineOffset: '1px',
      boxShadow: '0 0 0 3px rgba(253, 124, 124, 0.35)',
    },
    '& button:active': {
      background: '#FD7C7C',
      borderColor: '#FD7C7C',
      color: '#1e1e1f',
    },
    '& a:focus-visible': {
      outline: '2px solid #FD7C7C',
      outlineOffset: '1px',
    },
    '& a:active': {
      color: '#FD7C7C',
    },
    '& input:focus, & textarea:focus': {
      outline: '2px solid #FD7C7C',
      outlineOffset: '1px',
      borderColor: '#FD7C7C',
      boxShadow: '0 0 0 3px rgba(253, 124, 124, 0.35)',
    },
    '& select:focus': {
      outline: '2px solid #FD7C7C',
      outlineOffset: '1px',
      borderColor: '#FD7C7C',
      boxShadow: '0 0 0 3px rgba(253, 124, 124, 0.35)',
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