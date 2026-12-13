const themeButton = document.getElementById('themeToggle');
function updateThemeButton(){const dark=document.documentElement.dataset.theme==='dark';themeButton.textContent=dark?'☀':'☾';themeButton.setAttribute('aria-label',dark?'Switch to light mode':'Switch to dark mode');}
updateThemeButton();
themeButton.addEventListener('click',()=>{const theme=document.documentElement.dataset.theme==='dark'?'light':'dark';document.documentElement.dataset.theme=theme;try{localStorage.setItem('booking-theme',theme)}catch{}updateThemeButton();});
document.addEventListener('click',e=>{document.querySelectorAll('.dropdown[open]').forEach(d=>{if(!d.contains(e.target))d.open=false;});});

