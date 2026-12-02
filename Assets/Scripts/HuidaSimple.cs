/*
 * Archivo:      HuidaSimple.cs
 * Autora:       Karol Nathalia Gómez Serrano
 * Materia:      Videojuegos II
 * Profesor:     Nicolás Arrioja Landa Cosío
 * Descripción:  Inteligencia artificial de la LUCIÉRNAGA DORADA.
 *
 *               Hereda toda la máquina de estados de LuciernagaIA
 *               (Explorar, Huir, Recuperar, Capturada) y solo cambia la
 *               forma de huir: en lugar de la línea de visión usa el
 *               algoritmo de HUIDA de los mundos discretos, comparando
 *               las coordenadas X y Z con las del jugador y moviéndose en
 *               el sentido contrario. Además ve en todas direcciones
 *               (360 grados), por lo que es la más difícil de atrapar.
 */

/// Luciérnaga dorada: FSM compartida y huida por comparación de coordenadas.
public class HuidaSimple : LuciernagaIA { protected override bool Discreta=>true; }
