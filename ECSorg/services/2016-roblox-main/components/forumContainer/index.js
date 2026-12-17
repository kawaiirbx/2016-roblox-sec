import UserAdvertisement from "../userAdvertisement";
import {createUseStyles} from "react-jss";

const useStyles = createUseStyles({
  forumColumn: {
  },
  forumContainer: {
    minWidth: '900px',
    '& button:not(:disabled)': {
      background: '#e8a9c2',
      border: '1px solid #d88daa',
      color: '#1e1e1f',
      '&:hover': {
        background: '#de91ae',
        borderColor: '#ca7b99',
      },
    },
    '& button:focus, & button:focus-visible': {
      outline: '2px solid #e8a9c2',
      outlineOffset: '1px',
      boxShadow: '0 0 0 3px rgba(232, 169, 194, 0.35)',
    },
    '& button:active': {
      background: '#e8a9c2',
      borderColor: '#d88daa',
      color: '#1e1e1f',
    },
    '& a:focus-visible': {
      outline: '2px solid #e8a9c2',
      outlineOffset: '1px',
    },
    '& a:active': {
      color: '#d88daa',
    },
    '& input:focus, & textarea:focus': {
      outline: '2px solid #e8a9c2',
      outlineOffset: '1px',
      borderColor: '#d88daa',
      boxShadow: '0 0 0 3px rgba(232, 169, 194, 0.35)',
    },
    '& select:focus': {
      outline: '2px solid #e8a9c2',
      outlineOffset: '1px',
      borderColor: '#d88daa',
      boxShadow: '0 0 0 3px rgba(232, 169, 194, 0.35)',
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