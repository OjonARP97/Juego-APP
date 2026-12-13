// Ajustes del navegador para la versión web (sobre todo en celular).
// Evita que al mantener apretado con uno o dos dedos el navegador seleccione la pantalla,
// muestre el menú de "copiar" o haga zoom, porque eso le "roba" los dedos al juego.
mergeInto(LibraryManager.library, {
  JuegoAjustarNavegador: function () {
    var css = 'html,body,canvas,#unity-container,#unity-canvas{' +
      '-webkit-user-select:none;user-select:none;-webkit-touch-callout:none;' +
      'touch-action:none;-webkit-tap-highlight-color:transparent;}';
    var style = document.createElement('style');
    style.textContent = css;
    document.head.appendChild(style);
    var block = function (e) { e.preventDefault(); };
    document.addEventListener('contextmenu', block);
    document.addEventListener('selectstart', block);
    document.addEventListener('gesturestart', block);
  }
});
